using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IProjectMemberRepository
{
    /// <summary>Members with their accounts, ordered by user name.</summary>
    Task<IReadOnlyList<ProjectMember>> GetAllAsync(Guid projectId, CancellationToken ct = default);

    Task<ProjectMember?> GetAsync(Guid projectId, Guid userId, CancellationToken ct = default);

    Task<ProjectRole?> GetRoleAsync(Guid projectId, Guid userId, CancellationToken ct = default);

    /// <summary>Returns false when the user is a member already.</summary>
    Task<bool> TryAddAsync(ProjectMember member, CancellationToken ct = default);

    /// <summary>Keeps at least one manager, also when several changes come at once.</summary>
    Task<MemberChangeResult> ChangeRoleAsync(Guid projectId, Guid userId, ProjectRole role, CancellationToken ct = default);

    /// <inheritdoc cref="ChangeRoleAsync"/>
    Task<MemberChangeResult> RemoveAsync(Guid projectId, Guid userId, CancellationToken ct = default);
}
