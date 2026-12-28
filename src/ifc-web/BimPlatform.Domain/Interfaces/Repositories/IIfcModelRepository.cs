using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IIfcModelRepository
{
    Task<IfcModel?> GetByIdAsync(Guid id, CancellationToken ct = default);
    /// <summary>Null as long as the version is not read completely.</summary>
    Task<IfcModel?> GetOfVersionAsync(Guid projectId, Guid modelId, Guid versionId, CancellationToken ct = default);
    Task<IfcModel?> GetWithElementsAsync(Guid id, CancellationToken ct = default);
    Task<IfcModel> AddAsync(IfcModel model, CancellationToken ct = default);
    Task UpdateAsync(IfcModel model, CancellationToken ct = default);
    Task DeleteOfVersionAsync(Guid versionId, CancellationToken ct = default);
}
