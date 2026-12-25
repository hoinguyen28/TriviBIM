using System.Net;

namespace BimPlatform.Tests.Acceptance.A2;

/// <summary>The 15-minute lock (rules 14 and 24). These tests move the server clock.</summary>
public sealed class ReviewLockTests(AccountServer server) : IClassFixture<AccountServer>
{
    [Fact, Trait("Rule", "A2.14"), Trait("Rule", "A2.24")]
    public async Task A2_14_Attempts_during_the_lock_do_not_extend_it()
    {
        var user = await server.CreateAccountAsync();
        using var session = await server.SignInAsync(user);
        await server.FailLoginsAsync(user.Username, 5);

        foreach (var minutes in new[] { 5, 9 })
        {
            server.App.Clock.Advance(TimeSpan.FromMinutes(minutes));
            await server.FailLoginsAsync(user.Username, 6);
            (await server.TryTokenAsync(user.Username, "wrong pass phrase")).Expect(HttpStatusCode.Unauthorized, "token, wrong password");
            (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "right password while locked");
            (await ChangeAsync(session, "wrong pass phrase")).ExpectFieldError("currentPassword", "wrong password while locked");
        }

        server.App.Clock.Advance(TimeSpan.FromMinutes(1) + TimeSpan.FromSeconds(1));
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "15 minutes after the fifth failure");
    }

    [Fact, Trait("Rule", "A2.14")]
    public async Task A2_14_Count_starts_at_zero_after_the_lock()
    {
        var user = await server.CreateAccountAsync();
        await server.FailLoginsAsync(user.Username, 8);
        server.App.Clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1));

        await server.FailLoginsAsync(user.Username, 4);
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "four new failures do not lock");

        await server.FailLoginsAsync(user.Username, 5);
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "five new failures lock again");
        server.App.Clock.Advance(TimeSpan.FromMinutes(14));
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "the second lock is as long as the first");
    }

    [Fact, Trait("Rule", "A2.24"), Trait("Rule", "A2.14")]
    public async Task A2_24_Right_current_password_is_wrong_during_the_lock()
    {
        var user = await server.CreateAccountAsync();
        using var session = await server.SignInAsync(user);
        using var other = await server.SignInAsync(user);
        for (var i = 0; i < 5; i++)
            (await ChangeAsync(session, "wrong pass phrase " + i)).ExpectFieldError("currentPassword", "a guess");

        var wrong = await ChangeAsync(session, "wrong pass phrase");
        var right = await ChangeAsync(session, user.Password);

        right.ExpectFieldError("currentPassword", "the right password during the lock");
        Assert.Equal(wrong.BodyWithoutTraceId, right.BodyWithoutTraceId);
        (await other.MeAsync()).Expect(HttpStatusCode.OK, "nothing changed");

        server.App.Clock.Advance(TimeSpan.FromMinutes(15) + TimeSpan.FromSeconds(1));
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "the password is still the old one");
        (await ChangeAsync(session, user.Password)).Expect(HttpStatusCode.NoContent, "after the lock");
    }

    private static Task<ApiResponse> ChangeAsync(ApiCaller caller, string currentPassword) =>
        caller.PostAsync("/api/v1/auth/change-password", new { currentPassword, newPassword = "another pass phrase" });
}
