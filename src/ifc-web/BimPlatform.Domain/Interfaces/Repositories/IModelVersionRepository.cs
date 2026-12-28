using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IModelVersionRepository
{
    Task<ModelVersion?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>With its uploader.</summary>
    Task<ModelVersion?> GetAsync(Guid projectId, Guid modelId, Guid id, CancellationToken ct = default);

    /// <summary>Highest number first, with their uploaders.</summary>
    Task<IReadOnlyList<ModelVersion>> GetAllAsync(Guid projectId, Guid modelId, CancellationToken ct = default);

    /// <summary>
    /// Gives the upload the next number and takes its reserved file into use, both or nothing. Throws when the model
    /// is gone or when the content equals the newest version.
    /// </summary>
    Task<Guid> AddAsync(NewModelVersion upload, CancellationToken ct = default);

    /// <summary>Returns false when the version was deleted in the meantime.</summary>
    Task<bool> TrySetStatusAsync(Guid id, ModelVersionStatus status, string? parseErrorMessage = null, CancellationToken ct = default);

    /// <summary>Deletes the version and gives its file up. Returns false when there is none.</summary>
    Task<bool> TryDeleteAsync(Guid projectId, Guid modelId, Guid id, CancellationToken ct = default);
}
