using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class ProjectRepository : IProjectRepository
{
    private readonly BimPlatformDbContext _db;

    public ProjectRepository(BimPlatformDbContext db) => _db = db;

    public async Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);

    public Task<bool> ExistsAsync(Guid id, CancellationToken ct = default)
        => _db.Projects.AnyAsync(p => p.Id == id, ct);

    public async Task<ProjectOverview?> GetOverviewAsync(Guid id, Guid userId, CancellationToken ct = default)
        => await Overviews(_db.Projects.Where(p => p.Id == id), userId).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ProjectOverview>> GetOverviewsAsync(Guid userId, bool includeOthers, CancellationToken ct = default)
        => await Overviews(_db.Projects
                .Where(p => includeOthers || p.Members.Any(m => m.UserId == userId))
                .OrderByDescending(p => p.CreatedAt), userId)
            .ToListAsync(ct);

    public async Task<Project> AddAsync(Project project, CancellationToken ct = default)
    {
        await _db.Projects.AddAsync(project, ct);
        await _db.SaveChangesAsync(ct);
        return project;
    }

    public async Task<bool> TryUpdateAsync(Project project, CancellationToken ct = default)
    {
        _db.Projects.Update(project);
        try
        {
            await _db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }

    public async Task<bool> TryDeleteAsync(Guid id, CancellationToken ct = default)
    {
        _db.AllowLongDeletion();
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        // The project row keeps new models out, the model rows keep uploads out, until everything is deleted.
        await _db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Projects" WHERE "Id" = {id} FOR UPDATE""", ct);
        await _db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Models" WHERE "ProjectId" = {id} ORDER BY "Id" FOR UPDATE""", ct);
        await _db.ReleaseFilesAsync(_db.ModelVersions.Where(v => v.Model.ProjectId == id), ct);
        if (await _db.Projects.Where(p => p.Id == id).ExecuteDeleteAsync(ct) == 0)
            return false;
        await transaction.CommitAsync(ct);
        return true;
    }

    private static IQueryable<ProjectOverview> Overviews(IQueryable<Project> projects, Guid userId)
        => projects.AsNoTracking().Select(p => new ProjectOverview(
            p,
            p.Members.Where(m => m.UserId == userId).Select(m => (ProjectRole?)m.Role).FirstOrDefault(),
            p.Models.Count));
}
