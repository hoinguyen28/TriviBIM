namespace BimPlatform.Tests.Acceptance.A2;

internal static class AccountAdministration
{
    /// <summary>All requests of rules 25-28, each also with an unknown id or an empty body: the caller's right comes first.</summary>
    public static IEnumerable<(string Method, string Path, object? Body)> Requests(Guid userId)
    {
        object create = new
        {
            username = AccountServer.NewName("denied"), displayName = "Denied", password = "good pass phrase", isAdmin = true,
        };
        object update = new { displayName = "Denied", isAdmin = true, isDisabled = true };
        object reset = new { newPassword = "good pass phrase" };
        yield return ("GET", "/api/v1/users", null);
        yield return ("POST", "/api/v1/users", create);
        yield return ("POST", "/api/v1/users", new { });
        foreach (var id in new[] { userId, Guid.NewGuid() })
        {
            yield return ("PUT", $"/api/v1/users/{id}", update);
            yield return ("PUT", $"/api/v1/users/{id}", new { });
            yield return ("POST", $"/api/v1/users/{id}/reset-password", reset);
            yield return ("POST", $"/api/v1/users/{id}/reset-password", new { });
        }
    }
}
