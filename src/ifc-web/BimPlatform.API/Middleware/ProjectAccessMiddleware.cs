using BimPlatform.API.Authentication;
using BimPlatform.Application.Projects.Services;
using Microsoft.AspNetCore.Routing.Patterns;

namespace BimPlatform.API.Middleware;

/// <summary>
/// Checks the project right before the endpoint reads the request, so nobody uploads a file in vain
/// or learns from a validation error that a project exists.
/// </summary>
public class ProjectAccessMiddleware(RequestDelegate next, ILogger<ProjectAccessMiddleware> logger)
{
    private static readonly string[] ProjectsPath = ["api", "v1", "projects"];

    public async Task InvokeAsync(HttpContext context, ProjectAccess access)
    {
        if (context.GetEndpoint() is not RouteEndpoint endpoint || !IsBelowProject(endpoint))
        {
            await next(context);
            return;
        }

        if (await IsAllowedAsync(context, endpoint, access))
            await next(context);
        else
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
    }

    private async Task<bool> IsAllowedAsync(HttpContext context, RouteEndpoint endpoint, ProjectAccess access)
    {
        if (endpoint.Metadata.GetMetadata<RequireProjectRightAttribute>() is { } required
            && Guid.TryParse(context.GetRouteValue(RequireProjectRightAttribute.RouteValue)?.ToString(), out var projectId))
            return await access.HasRightAsync(projectId, required.Right, context.RequestAborted);

        logger.LogError("{Endpoint} does not declare the project right it needs, so it is closed.", endpoint.DisplayName);
        return false;
    }

    private static bool IsBelowProject(RouteEndpoint endpoint)
    {
        var segments = endpoint.RoutePattern.PathSegments;
        return segments.Count > ProjectsPath.Length && ProjectsPath.Zip(segments).All(pair =>
            pair.Second is { IsSimple: true, Parts: [RoutePatternLiteralPart literal] }
            && literal.Content.Equals(pair.First, StringComparison.OrdinalIgnoreCase));
    }
}
