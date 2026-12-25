using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IIfcFileRepository
{
    Task<IfcFile?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IfcFile?> GetInProjectAsync(Guid projectId, Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<IfcFile>> GetByProjectAsync(Guid projectId, CancellationToken ct = default);
    Task<IfcFile> AddAsync(IfcFile file, CancellationToken ct = default);
    Task UpdateAsync(IfcFile file, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
