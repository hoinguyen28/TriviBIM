using BimPlatform.Domain.Enums;
using Microsoft.AspNetCore.Authorization;

namespace BimPlatform.API.Authentication;

/// <summary>The right an endpoint below a project needs. The route must name the project "projectId".</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class RequireProjectRightAttribute(ProjectRight right) : AuthorizeAttribute
{
    public const string RouteValue = "projectId";

    public ProjectRight Right { get; } = right;
}
