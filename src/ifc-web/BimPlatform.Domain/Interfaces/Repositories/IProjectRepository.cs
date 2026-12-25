using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<ProjectOverview?> GetOverviewAsync(Guid id, Guid userId, CancellationToken ct = default);

    /// <summary>Newest first. Only projects of the user unless <paramref name="includeOthers"/> is set.</summary>
    Task<IReadOnlyList<ProjectOverview>> GetOverviewsAsync(Guid userId, bool includeOthers, CancellationToken ct = default);

    Task<Project> AddAsync(Project project, CancellationToken ct = default);
    Task UpdateAsync(Project project, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
