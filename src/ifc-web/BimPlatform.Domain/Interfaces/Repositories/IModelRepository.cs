using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IModelRepository
{
    Task<ModelOverview?> GetOverviewAsync(Guid projectId, Guid id, CancellationToken ct = default);

    /// <summary>Ordered by name without regard to case.</summary>
    Task<IReadOnlyList<ModelOverview>> GetOverviewsAsync(Guid projectId, CancellationToken ct = default);

    /// <summary>Throws when the name is taken or the project was deleted in the meantime.</summary>
    Task AddAsync(Model model, CancellationToken ct = default);

    /// <summary>Throws when the name is taken. Returns false when there is no such model.</summary>
    Task<bool> TryRenameAsync(Guid projectId, Guid id, string name, CancellationToken ct = default);

    /// <summary>Deletes the model with its versions and gives their files up. Returns false when there is none.</summary>
    Task<bool> TryDeleteAsync(Guid projectId, Guid id, CancellationToken ct = default);
}
