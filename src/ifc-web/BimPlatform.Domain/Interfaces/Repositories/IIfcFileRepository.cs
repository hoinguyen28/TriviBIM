using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IIfcFileRepository
{
    Task<IfcFile?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IfcFile?> GetInProjectAsync(Guid projectId, Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<IfcFile>> GetByProjectAsync(Guid projectId, CancellationToken ct = default);
    /// <summary>Throws when the project was deleted in the meantime.</summary>
    Task<IfcFile> AddAsync(IfcFile file, CancellationToken ct = default);
    Task UpdateAsync(IfcFile file, CancellationToken ct = default);

    /// <summary>Returns false when the file was deleted in the meantime.</summary>
    Task<bool> TryDeleteAsync(Guid id, CancellationToken ct = default);
}
