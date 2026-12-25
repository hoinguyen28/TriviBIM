using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class PasswordTests(AccountServer server) : IClassFixture<AccountServer>
{
    private const string NewPassword = "  a new pass phrase  ";

    [Fact, Trait("Rule", "A2.24")]
    public async Task A2_24_Change_keeps_this_session_and_ends_all_others()
    {
        var user = await server.CreateAccountAsync();
        var bystander = await server.CreateAccountAsync();
        using var current = await server.SignInAsync(user);
        using var other = await server.SignInAsync(user);
        using var stranger = await server.SignInAsync(bystander);
        var tokens = new[] { await server.IssueTokenAsync(user), await server.IssueTokenAsync(user) };
        var strangerToken = await server.IssueTokenAsync(bystander);

        (await ChangeAsync(current, user.Password, NewPassword)).Expect(HttpStatusCode.NoContent, "change the password");

        (await current.MeAsync()).Expect(HttpStatusCode.OK, "the current session continues");
        (await other.MeAsync()).Expect(HttpStatusCode.Unauthorized, "the other session ended");
        (await server.WithCookie(other.Cookie).MeAsync()).Expect(HttpStatusCode.Unauthorized, "also for a copied cookie");
        foreach (var token in tokens)
            (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.Unauthorized, "the tokens stopped");
        (await stranger.MeAsync()).Expect(HttpStatusCode.OK, "sessions of other users stay");
        (await server.WithToken(strangerToken.Token).MeAsync()).Expect(HttpStatusCode.OK, "tokens of other users stay");
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "the old password");
        (await server.TryLoginAsync(user.Username, NewPassword.Trim())).Expect(HttpStatusCode.Unauthorized, "the trimmed password");
        (await server.TryLoginAsync(user.Username, NewPassword)).Expect(HttpStatusCode.OK, "the new password");
        (await current.PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.NoContent, "the current session can still sign out");
        (await current.MeAsync()).Expect(HttpStatusCode.Unauthorized, "and then it ends");
    }

    [Fact, Trait("Rule", "A2.24")]
    public async Task A2_24_Wrong_current_password_changes_nothing()
    {
        var user = await server.CreateAccountAsync();
        using var current = await server.SignInAsync(user);
        using var other = await server.SignInAsync(user);
        var token = await server.IssueTokenAsync(user);

        foreach (var guess in new[] { "wrong pass phrase", user.Password + " ", user.Password.ToUpperInvariant() })
            (await ChangeAsync(current, guess, NewPassword)).ExpectFieldError("currentPassword", "wrong current password");

        (await current.MeAsync()).Expect(HttpStatusCode.OK, "this session stays");
        (await other.MeAsync()).Expect(HttpStatusCode.OK, "the other session stays");
        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.OK, "the token stays");
        (await server.TryLoginAsync(user.Username, NewPassword)).Expect(HttpStatusCode.Unauthorized, "the new password was not set");
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "the old password still works");
    }

    [Fact, Trait("Rule", "A2.24"), Trait("Rule", "A2.14")]
    public async Task A2_24_Wrong_current_password_adds_to_failed_sign_ins()
    {
        var user = await server.CreateAccountAsync();
        using var session = await server.SignInAsync(user);
        await server.FailLoginsAsync(user.Username, 4);

        (await ChangeAsync(session, "wrong pass phrase", NewPassword)).ExpectFieldError("currentPassword", "the fifth failure");

        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "the account is locked");
        (await session.MeAsync()).Expect(HttpStatusCode.OK, "the session keeps working");
    }

    [Fact, Trait("Rule", "A2.28"), Trait("Rule", "A2.14")]
    public async Task A2_28_Reset_ends_all_sessions_and_tokens_and_clears_the_lock()
    {
        using var admin = await server.SignInAsRootAsync();
        var user = await AccountServer.CreateAccountAsync(admin);
        using var first = await server.SignInAsync(user);
        using var second = await server.SignInAsync(user);
        var token = await server.IssueTokenAsync(user);
        await server.FailLoginsAsync(user.Username, 5);
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "locked before the reset");

        (await admin.PostAsync($"/api/v1/users/{user.UserId}/reset-password", new { newPassword = NewPassword }))
            .Expect(HttpStatusCode.NoContent, "reset");

        (await first.MeAsync()).Expect(HttpStatusCode.Unauthorized, "first session");
        (await second.MeAsync()).Expect(HttpStatusCode.Unauthorized, "second session");
        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.Unauthorized, "token");
        (await server.TryLoginAsync(user.Username, NewPassword)).Expect(HttpStatusCode.OK, "the new password works at once");
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "the old password");
        (await admin.MeAsync()).Expect(HttpStatusCode.OK, "the administrator stays signed in");
    }

    [Fact, Trait("Rule", "A2.28")]
    public async Task A2_28_Reset_of_the_own_password_ends_the_own_sessions_too()
    {
        var admin = await server.CreateAccountAsync(isAdmin: true);
        using var session = await server.SignInAsync(admin);

        (await session.PostAsync($"/api/v1/users/{admin.UserId}/reset-password", new { newPassword = NewPassword }))
            .Expect(HttpStatusCode.NoContent, "reset");

        (await session.MeAsync()).Expect(HttpStatusCode.Unauthorized, "all sessions of that user stop");
        (await server.TryLoginAsync(admin.Username, NewPassword)).Expect(HttpStatusCode.OK, "the new password");
    }

    [Fact, Trait("Rule", "A2.28")]
    public async Task A2_28_Reset_for_an_unknown_id_is_404()
    {
        using var admin = await server.SignInAsRootAsync();

        (await admin.PostAsync($"/api/v1/users/{Guid.NewGuid()}/reset-password", new { newPassword = NewPassword }))
            .ExpectProblem(HttpStatusCode.NotFound, "unknown id");
    }

    private static Task<ApiResponse> ChangeAsync(ApiCaller caller, string currentPassword, string newPassword) =>
        caller.PostAsync("/api/v1/auth/change-password", new { currentPassword, newPassword });
}
