namespace BimPlatform.API.Authentication;

public static class BearerHeader
{
    private const string Scheme = "Bearer";

    /// <summary>Null without a bearer header. An empty or broken one gives a value that matches no token.</summary>
    public static string? Read(HttpRequest request)
    {
        var header = request.Headers.Authorization.ToString().Trim();
        if (!header.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase))
            return null;
        var rest = header[Scheme.Length..];
        return rest.Length == 0 || char.IsWhiteSpace(rest[0]) ? rest.Trim() : null;
    }
}
