using Microsoft.Net.Http.Headers;

namespace BimPlatform.API.Startup;

/// <summary>Serves the built web pages under <c>/viewer/</c>.</summary>
public static class ViewerPages
{
    private const string Folder = "/viewer";
    private const string Home = Folder + "/";

    // Their names contain a hash of the content.
    private const string Assets = Folder + "/assets";

    public static void UseViewerPages(this WebApplication app)
    {
        var files = new StaticFileOptions { OnPrepareResponse = file => SetCaching(file.Context) };

        // Not a route: routes do not tell "/viewer" from "/viewer/", and the pages use relative addresses.
        app.Use((context, next) =>
        {
            if (!IsRead(context.Request.Method) || RightAddress(context.Request.Path) is not { } address)
                return next(context);
            context.Response.Redirect(context.Request.PathBase + address + context.Request.QueryString);
            return Task.CompletedTask;
        });
        app.UseStaticFiles(files);
        app.MapFallbackToFile("viewer/{**path:nonfile}", "viewer/index.html", files);
    }

    /// <summary>Where a slightly different address belongs, or null when it is right or not about the pages.</summary>
    private static PathString? RightAddress(PathString path)
    {
        if (path.Value is null or "" or "/")
            return Home;
        if (!path.StartsWithSegments(Folder, StringComparison.OrdinalIgnoreCase, out var rest)
            || path.Value.StartsWith(Home, StringComparison.Ordinal))
            return null;
        return Home + rest.Value?.TrimStart('/');
    }

    private static bool IsRead(string method) => HttpMethods.IsGet(method) || HttpMethods.IsHead(method);

    private static void SetCaching(HttpContext context)
        => context.Response.Headers[HeaderNames.CacheControl] = context.Request.Path.StartsWithSegments(Assets)
            ? "public, max-age=31536000, immutable"
            : "no-cache";
}
