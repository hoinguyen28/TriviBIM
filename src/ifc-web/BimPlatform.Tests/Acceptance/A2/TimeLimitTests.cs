using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

/// <summary>These tests move the server clock, so each one signs in again after every other test.</summary>
public sealed class TimeLimitTests(AccountServer server) : IClassFixture<AccountServer>
{
    [Fact, Trait("Rule", "A2.Session")]
    public async Task A2_Session_ends_after_12_hours_without_a_request()
    {
        var user = await server.CreateAccountAsync();
        using var used = await server.SignInAsync(user);
        using var idle = await server.SignInAsync(user);

        // Five hours is before the half of the limit, where the usual sliding expiration does not renew.
        foreach (var hours in new[] { 5, 11, 11, 5, 11 })
        {
            server.App.Clock.Advance(TimeSpan.FromHours(hours));
            (await used.MeAsync()).Expect(HttpStatusCode.OK, $"a request after {hours} hours");
        }
        (await idle.MeAsync()).Expect(HttpStatusCode.Unauthorized, "never used after sign-in");

        server.App.Clock.Advance(TimeSpan.FromHours(12) + TimeSpan.FromMinutes(1));
        (await used.MeAsync()).Expect(HttpStatusCode.Unauthorized, "12 hours without a request");
        (await used.MeAsync()).Expect(HttpStatusCode.Unauthorized, "an ended session does not come back");
        (await server.WithCookie(used.Cookie).MeAsync()).Expect(HttpStatusCode.Unauthorized, "a copied cookie does not outlive it");
    }

    [Fact, Trait("Rule", "A2.14")]
    public async Task A2_14_Lock_ends_after_15_minutes()
    {
        var user = await server.CreateAccountAsync();
        await server.FailLoginsAsync(user.Username, 5);

        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "locked at once");
        server.App.Clock.Advance(TimeSpan.FromMinutes(14));
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "login after 14 minutes");
        (await server.TryTokenAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "token after 14 minutes");

        server.App.Clock.Advance(TimeSpan.FromMinutes(1) + TimeSpan.FromSeconds(1));
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "after 15 minutes");
        await server.FailLoginsAsync(user.Username, 4);
        (await server.TryTokenAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "the success started a new count");
    }

    [Fact, Trait("Rule", "A2.16"), Trait("Rule", "A2.19"), Trait("Rule", "A2.23")]
    public async Task A2_16_Token_is_valid_for_90_days()
    {
        var user = await server.CreateAccountAsync();
        var token = await server.IssueTokenAsync(user);
        using var addIn = server.WithToken(token.Token);

        server.App.Clock.Advance(TimeSpan.FromDays(89));
        (await addIn.MeAsync()).Expect(HttpStatusCode.OK, "after 89 days");

        server.App.Clock.Advance(TimeSpan.FromDays(1) + TimeSpan.FromMinutes(1));
        (await addIn.MeAsync()).ExpectProblem(HttpStatusCode.Unauthorized, "after 90 days, also when it was used");
        using var session = await server.SignInAsync(user);
        (await server.WithToken(token.Token, session.Cookie).MeAsync()).Expect(HttpStatusCode.Unauthorized, "expired token with a valid session");
        var list = await session.GetAsync("/api/v1/auth/tokens");
        list.Expect(HttpStatusCode.OK, "list tokens");
        list.Json.GetArrayLength().Should().Be(0, "an expired token is not active");
    }
}
