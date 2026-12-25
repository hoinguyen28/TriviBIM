using System.Net;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class RestartTests(AccountServer server) : IClassFixture<AccountServer>
{
    [Fact, Trait("Rule", "A2.12"), Trait("Rule", "A2.11"), Trait("Rule", "A2.14")]
    public async Task A2_12_Restart_keeps_sessions_tokens_sign_outs_and_locks()
    {
        var user = await server.CreateAccountAsync();
        var locked = await server.CreateAccountAsync();
        using var session = await server.SignInAsync(user);
        using var ended = await server.SignInAsync(user);
        var token = await server.IssueTokenAsync(user);
        var revoked = await server.IssueTokenAsync(user);
        (await ended.PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.NoContent, "end one session");
        (await server.WithToken(revoked.Token).PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.NoContent, "revoke one token");
        await server.FailLoginsAsync(locked.Username, 5);

        await server.App.RestartAsync();

        (await server.WithCookie(session.Cookie).MeAsync()).Expect(HttpStatusCode.OK, "the session survives");
        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.OK, "the token survives");
        (await server.WithCookie(ended.Cookie).MeAsync()).Expect(HttpStatusCode.Unauthorized, "the ended session stays ended");
        (await server.WithToken(revoked.Token).MeAsync()).Expect(HttpStatusCode.Unauthorized, "the revoked token stays revoked");
        (await server.TryLoginAsync(locked.Username, locked.Password)).Expect(HttpStatusCode.Unauthorized, "a restart does not end the lock");
    }
}
