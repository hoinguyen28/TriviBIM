using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class ModelRepository(BimPlatformDbContext db) : IModelRepository
{
    public async Task<ModelOverview?> GetOverviewAsync(Guid projectId, Guid id, CancellationToken ct = default)
        => (await ReadOverviewsAsync(Find(projectId, id), ct)).SingleOrDefault();

    public async Task<IReadOnlyList<ModelOverview>> GetOverviewsAsync(Guid projectId, CancellationToken ct = default)
        => await ReadOverviewsAsync(db.Models.Where(m => m.ProjectId == projectId).OrderBy(m => m.NormalizedName), ct);

    public async Task AddAsync(Model model, CancellationToken ct = default)
    {
        db.Models.Add(model);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ModelNameTakenException();
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new ProjectNotFoundException(model.ProjectId);
        }
    }

    public async Task<bool> TryRenameAsync(Guid projectId, Guid id, string name, CancellationToken ct = default)
    {
        var normalized = Model.Normalize(name);
        try
        {
            return await Find(projectId, id).ExecuteUpdateAsync(set => set
                .SetProperty(m => m.Name, name)
                .SetProperty(m => m.NormalizedName, normalized), ct) > 0;
        }
        catch (Exception ex) when (IsNameTaken(ex))
        {
            throw new ModelNameTakenException();
        }
    }

    public async Task<bool> TryDeleteAsync(Guid projectId, Guid id, CancellationToken ct = default)
    {
        db.AllowLongDeletion();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (await db.LockModelAsync(projectId, id, ct) is null)
            return false;

        await db.ReleaseFilesAsync(db.ModelVersions.Where(v => v.ModelId == id), ct);
        await Find(projectId, id).ExecuteDeleteAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    // Models that take each other's names at once wait for each other, which the database ends as a deadlock.
    // EF Core wraps that error, because it could go away by itself.
    private static bool IsNameTaken(Exception ex)
        => ex.GetBaseException() is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.DeadlockDetected };

    private IQueryable<Model> Find(Guid projectId, Guid id) => db.Models.Where(m => m.Id == id && m.ProjectId == projectId);

    private static async Task<IReadOnlyList<ModelOverview>> ReadOverviewsAsync(IQueryable<Model> models, CancellationToken ct)
    {
        var rows = await models.AsNoTracking()
            .Include(m => m.Versions.OrderByDescending(v => v.Number).Take(1)).ThenInclude(v => v.UploadedBy)
            .Select(m => new { Model = m, VersionCount = m.Versions.Count })
            .ToListAsync(ct);
        return rows.Select(r => new ModelOverview(r.Model, r.VersionCount, r.Model.Versions.SingleOrDefault())).ToList();
    }
}
