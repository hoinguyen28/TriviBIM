using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IIfcModelRepository
{
    Task<IfcModel?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IfcModel?> GetInProjectAsync(Guid projectId, Guid ifcFileId, CancellationToken ct = default);
    Task<IfcModel?> GetWithElementsAsync(Guid id, CancellationToken ct = default);
    Task<IfcModel> AddAsync(IfcModel model, CancellationToken ct = default);
    Task UpdateAsync(IfcModel model, CancellationToken ct = default);
}
