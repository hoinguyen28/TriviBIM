namespace BimPlatform.API.Authentication;

public static class SessionCookie
{
    // Browsers accept the __Host- prefix only with Secure, path "/" and no domain, so no other host can set it.
    private const string Name = "__Host-trivibim-session";

    public static string? Read(HttpRequest request) => request.Cookies[Name];

    public static void Write(HttpResponse response, string secret) => response.Cookies.Append(Name, secret, Options);

    public static void Remove(HttpResponse response) => response.Cookies.Delete(Name, Options);

    private static CookieOptions Options => new() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Strict, Path = "/" };
}
