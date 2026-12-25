using BimPlatform.API.Authentication;
using BimPlatform.Application.Projects.Services;

namespace BimPlatform.API.Middleware;

/// <summary>
/// Checks the project right before the endpoint reads the request, so nobody uploads a file in vain
/// or learns from a validation error that a project exists.
/// </summary>
public class ProjectAccessMiddleware(RequestDelegate next, ILogger<ProjectAccessMiddleware> logger)
{
    private const string Projects = "/api/v1/projects";

    public async Task InvokeAsync(HttpContext context, ProjectAccess access)
    {
        if (!IsBelowProject(context) || await IsAllowedAsync(context, access))
            await next(context);
        else
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
    }

    // Judged by the address and not by the route template: a later route can reach a project with another template.
    private static bool IsBelowProject(HttpContext context)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<UnknownAddressAttribute>() is not null)
            return false;
        return context.GetRouteValue(RequireProjectRightAttribute.RouteValue) is not null
            || (context.Request.Path.StartsWithSegments(Projects, out var rest) && rest.Value?.Trim('/').Length > 0);
    }

    private async Task<bool> IsAllowedAsync(HttpContext context, ProjectAccess access)
    {
        var endpoint = context.GetEndpoint();
        if (endpoint?.Metadata.GetMetadata<RequireProjectRightAttribute>() is { } required
            && Guid.TryParse(context.GetRouteValue(RequireProjectRightAttribute.RouteValue)?.ToString(), out var projectId))
            return await access.HasRightAsync(projectId, required.Right, context.RequestAborted);

        logger.LogError("{Endpoint} does not declare the project right it needs, so it is closed.", endpoint?.DisplayName);
        return false;
    }
}
