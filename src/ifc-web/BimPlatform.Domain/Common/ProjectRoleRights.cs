using BimPlatform.Domain.Enums;

namespace BimPlatform.Domain.Common;

/// <summary>The only table of what a role may do.</summary>
public static class ProjectRoleRights
{
    private static readonly Dictionary<ProjectRole, ProjectRight[]> Rights = new()
    {
        [ProjectRole.Viewer] = [ProjectRight.Read],
        [ProjectRole.Checker] = [ProjectRight.Read],
        [ProjectRole.Engineer] = [ProjectRight.Read, ProjectRight.UploadFiles],
        [ProjectRole.Manager] = [ProjectRight.Read, ProjectRight.UploadFiles, ProjectRight.Manage],
    };

    public static bool Allows(this ProjectRole role, ProjectRight right) => Rights[role].Contains(right);
}
