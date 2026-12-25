namespace BimPlatform.API.Authentication;

public static class AuthorizationPolicies
{
    /// <summary>A person at a web page; add-in tokens are refused.</summary>
    public const string WebSession = "WebSession";

    /// <summary>An administrator in a web session.</summary>
    public const string Administrator = "Administrator";
}
