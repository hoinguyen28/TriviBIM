using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IProjectRepository
{
    Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<Project?> GetByIdWithFilesAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Project>> GetByOwnerAsync(string ownerId, CancellationToken ct = default);
    Task<Project> AddAsync(Project project, CancellationToken ct = default);
    Task UpdateAsync(Project project, CancellationToken ct = default);
    Task DeleteAsync(Guid id, CancellationToken ct = default);
}
