using BimPlatform.API.Authentication;

namespace BimPlatform.API.Middleware;

/// <summary>
/// A page on another site can make the browser send the session cookie, but cannot add this header.
/// Runs after authorization, so a request without a sign-in is answered with 401 first.
/// </summary>
public class CsrfMiddleware(RequestDelegate next)
{
    private const string Header = "X-CSRF";

    public async Task InvokeAsync(HttpContext context)
    {
        if (IsReadOnly(context.Request.Method)
            || context.User.Identity?.AuthenticationType == AuthenticationSchemes.AccessToken
            || context.GetEndpoint()?.Metadata.GetMetadata<UnknownAddressAttribute>() is not null
            || context.Request.Headers[Header] is ["1"])
            await next(context);
        else
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
    }

    private static bool IsReadOnly(string method)
        => HttpMethods.IsGet(method) || HttpMethods.IsHead(method) || HttpMethods.IsOptions(method) || HttpMethods.IsTrace(method);
}
