using System.Diagnostics.CodeAnalysis;
using BimPlatform.Domain.Enums;

namespace BimPlatform.Application.ProjectMembers.Rules;

/// <summary>The role texts of the API. Fixed here, so that renaming an enum value cannot change the API.</summary>
public static class ProjectRoleNames
{
    private static readonly Dictionary<string, ProjectRole> Roles = new()
    {
        ["viewer"] = ProjectRole.Viewer,
        ["engineer"] = ProjectRole.Engineer,
        ["checker"] = ProjectRole.Checker,
        ["manager"] = ProjectRole.Manager,
    };

    private static readonly Dictionary<ProjectRole, string> Names = Roles.ToDictionary(r => r.Value, r => r.Key);

    public static bool IsKnown([NotNullWhen(true)] string? name) => name is not null && Roles.ContainsKey(name);

    public static ProjectRole Parse(string name) => Roles[name];

    public static string Of(ProjectRole role) => Names[role];
}
