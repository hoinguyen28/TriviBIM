using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class IfcModelRepository : IIfcModelRepository
{
    private readonly BimPlatformDbContext _db;

    public IfcModelRepository(BimPlatformDbContext db) => _db = db;

    public async Task<IfcModel?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.IfcModels.FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IfcModel?> GetOfVersionAsync(Guid projectId, Guid modelId, Guid versionId, CancellationToken ct = default)
        => await _db.IfcModels.FirstOrDefaultAsync(
            m => m.VersionId == versionId && m.Version.Status == ModelVersionStatus.Parsed
                && m.Version.ModelId == modelId && m.Version.Model.ProjectId == projectId, ct);

    public async Task<IfcModel?> GetWithElementsAsync(Guid id, CancellationToken ct = default)
        => await _db.IfcModels.Include(m => m.Elements)
            .FirstOrDefaultAsync(m => m.Id == id, ct);

    public async Task<IfcModel> AddAsync(IfcModel model, CancellationToken ct = default)
    {
        await _db.IfcModels.AddAsync(model, ct);
        await _db.SaveChangesAsync(ct);
        return model;
    }

    public async Task UpdateAsync(IfcModel model, CancellationToken ct = default)
    {
        _db.IfcModels.Update(model);
        await _db.SaveChangesAsync(ct);
    }

    public Task DeleteOfVersionAsync(Guid versionId, CancellationToken ct = default)
        => _db.IfcModels.Where(m => m.VersionId == versionId).ExecuteDeleteAsync(ct);
}
