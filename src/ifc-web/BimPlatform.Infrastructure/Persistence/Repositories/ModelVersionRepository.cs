using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class ModelVersionRepository(BimPlatformDbContext db) : IModelVersionRepository
{
    public Task<ModelVersion?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.ModelVersions.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id, ct);

    public Task<ModelVersion?> GetAsync(Guid projectId, Guid modelId, Guid id, CancellationToken ct = default)
        => InModel(projectId, modelId).AsNoTracking().Include(v => v.UploadedBy).FirstOrDefaultAsync(v => v.Id == id, ct);

    public async Task<IReadOnlyList<ModelVersion>> GetAllAsync(Guid projectId, Guid modelId, CancellationToken ct = default)
        => await InModel(projectId, modelId).AsNoTracking().Include(v => v.UploadedBy)
            .OrderByDescending(v => v.Number).ToListAsync(ct);

    public async Task<Guid> AddAsync(NewModelVersion upload, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var model = await db.LockModelAsync(upload.ProjectId, upload.ModelId, ct)
            ?? throw new ModelNotFoundException(upload.ModelId);

        var newest = await db.ModelVersions.Where(v => v.ModelId == model.Id)
            .OrderByDescending(v => v.Number).Select(v => new { v.Number, v.Sha256 }).FirstOrDefaultAsync(ct);
        if (newest?.Sha256 == upload.Sha256)
            throw new SameContentException(newest.Number);

        var version = new ModelVersion(model.TakeNextVersionNumber(), upload);
        db.ModelVersions.Add(version);
        await db.SaveChangesAsync(ct);
        if (await db.UnusedFiles.Where(f => f.StoragePath == upload.StoragePath.Value && f.IsReserved).ExecuteDeleteAsync(ct) != 1)
            throw new InvalidOperationException("The uploaded file is not reserved any more.");
        await transaction.CommitAsync(ct);
        return version.Id;
    }

    public async Task<bool> TrySetStatusAsync(
        Guid id, ModelVersionStatus status, string? parseErrorMessage = null, CancellationToken ct = default)
        => await db.ModelVersions.Where(v => v.Id == id).ExecuteUpdateAsync(set => set
            .SetProperty(v => v.Status, status)
            .SetProperty(v => v.ParseErrorMessage, parseErrorMessage)
            .SetProperty(v => v.UpdatedAt, DateTime.UtcNow), ct) > 0;

    public async Task<bool> TryDeleteAsync(Guid projectId, Guid modelId, Guid id, CancellationToken ct = default)
    {
        db.AllowLongDeletion();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (await db.LockModelAsync(projectId, modelId, ct) is null)
            return false;

        var version = db.ModelVersions.Where(v => v.Id == id && v.ModelId == modelId);
        await db.ReleaseFilesAsync(version, ct);
        if (await version.ExecuteDeleteAsync(ct) == 0)
            return false;
        await transaction.CommitAsync(ct);
        return true;
    }

    private IQueryable<ModelVersion> InModel(Guid projectId, Guid modelId)
        => db.ModelVersions.Where(v => v.ModelId == modelId && v.Model.ProjectId == projectId);
}
