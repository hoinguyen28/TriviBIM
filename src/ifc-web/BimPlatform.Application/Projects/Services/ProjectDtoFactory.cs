using BimPlatform.Application.DTOs;
using BimPlatform.Application.ProjectMembers.Rules;
using BimPlatform.Domain.Interfaces.Repositories;

namespace BimPlatform.Application.Projects.Services;

public class ProjectDtoFactory(ProjectAccess access)
{
    public ProjectDto Create(ProjectOverview overview)
    {
        var project = overview.Project;
        return new ProjectDto(project.Id, project.Name, project.Description,
            ProjectRoleNames.Of(access.EffectiveRole(overview.MemberRole)!.Value),
            overview.IfcFileCount, project.CreatedAt, project.UpdatedAt);
    }
}
