using BimPlatform.Application.Common.Interfaces;
using BimPlatform.Domain.Common;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;

namespace BimPlatform.Application.Projects.Services;

/// <summary>Decides what the current user may do in a project. Read from the database for every request.</summary>
public class ProjectAccess(IProjectRepository projects, ICurrentUserService currentUser)
{
    /// <summary>Throws for a project that does not exist or that the user must not know about: both look the same.</summary>
    public async Task<bool> HasRightAsync(Guid projectId, ProjectRight right, CancellationToken ct)
    {
        var overview = await projects.GetOverviewAsync(projectId, currentUser.AccountId, ct);
        var role = overview is null ? null : EffectiveRole(overview.MemberRole);
        return role?.Allows(right) ?? throw new ProjectNotFoundException(projectId);
    }

    public ProjectRole? EffectiveRole(ProjectRole? memberRole) => currentUser.IsAdministrator ? ProjectRole.Manager : memberRole;
}
