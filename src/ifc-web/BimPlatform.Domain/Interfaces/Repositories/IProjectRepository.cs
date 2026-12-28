using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<bool> ExistsAsync(Guid id, CancellationToken ct = default);
    Task<ProjectOverview?> GetOverviewAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Newest first. Only projects of the user unless <paramref name="includeOthers"/> is set.</summary>
    Task<IReadOnlyList<ProjectOverview>> GetOverviewsAsync(Guid userId, bool includeOthers, CancellationToken ct = default);

    Task<Project> AddAsync(Project project, CancellationToken ct = default);

    /// <summary>Returns false when the project was deleted in the meantime.</summary>
    Task<bool> TryUpdateAsync(Project project, CancellationToken ct = default);

    /// <summary>Deletes the project with everything in it and gives the files up. Returns false when there is none.</summary>
    Task<bool> TryDeleteAsync(Guid id, CancellationToken ct = default);
}
