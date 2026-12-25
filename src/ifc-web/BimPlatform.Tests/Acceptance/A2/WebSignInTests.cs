using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class WebSignInTests(AccountServer server) : IClassFixture<AccountServer>
{
    [Theory, Trait("Rule", "A2.8"), Trait("Rule", "A2.10")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A2_8_Login_and_me_return_exactly_the_profile(bool isAdmin)
    {
        var user = await server.CreateAccountAsync(isAdmin);
        using var caller = server.Anonymous();

        var login = await caller.PostAsync("/api/v1/auth/login", new { username = user.Username, password = user.Password });
        login.Expect(HttpStatusCode.OK, "login");
        ExpectProfile(login, user);
        login.SetCookies.Should().NotBeEmpty();

        var me = await caller.MeAsync();
        me.Expect(HttpStatusCode.OK, "me");
        ExpectProfile(me, user);
    }

    private static void ExpectProfile(ApiResponse response, Account user)
    {
        response.Json.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("userId", "username", "displayName", "isAdmin");
        response.Json.GetProperty("userId").GetGuid().Should().Be(user.UserId);
        response.Json.GetProperty("username").GetString().Should().Be(user.Username);
        response.Json.GetProperty("displayName").GetString().Should().Be(user.DisplayName);
        response.Json.GetProperty("isAdmin").GetBoolean().Should().Be(user.IsAdmin);
    }

    [Fact, Trait("Rule", "A2.9")]
    public async Task A2_9_Cookie_has_the_required_attributes()
    {
        var login = await server.TryLoginAsync(server.Root.Username, server.Root.Password);
        login.Expect(HttpStatusCode.OK, "login");

        login.SetCookies.Should().NotBeEmpty();
        foreach (var cookie in login.SetCookies)
        {
            var parts = cookie.Split(';').Select(p => p.Trim()).ToList();
            parts[0].Should().StartWith("__Host-");
            var attributes = parts.Skip(1).Select(p => p.ToLowerInvariant()).ToList();
            attributes.Should().Contain(["httponly", "secure", "samesite=strict", "path=/"]);
            attributes.Should().NotContain(a => a.StartsWith("domain"), "browsers refuse a __Host- cookie with a domain");
        }
    }

    [Fact, Trait("Rule", "A2.8")]
    public async Task A2_8_Login_never_takes_over_a_session_value_sent_by_the_client()
    {
        var victim = await server.CreateAccountAsync();
        var attacker = await server.CreateAccountAsync();
        using var planted = await server.SignInAsync(attacker);
        using var browser = server.WithCookie(planted.Cookie);

        var login = await browser.PostAsync("/api/v1/auth/login", new { username = victim.Username, password = victim.Password });

        login.Expect(HttpStatusCode.OK, "login with an existing cookie");
        login.CookiePairs.Should().NotBeEmpty().And.NotBe(planted.Cookie);
        var me = await server.WithCookie(planted.Cookie).MeAsync();
        if (me.Status == HttpStatusCode.OK)
            me.Json.GetProperty("userId").GetGuid().Should().Be(attacker.UserId, "the planted session must not become the victim's");
    }

    [Theory, Trait("Rule", "A2.10")]
    [InlineData("GET", "/api/v1/auth/me")]
    [InlineData("GET", "/api/v1/auth/tokens")]
    [InlineData("DELETE", "/api/v1/auth/tokens/6b0fe1a4-0000-4000-8000-000000000001")]
    [InlineData("POST", "/api/v1/auth/change-password")]
    [InlineData("GET", "/api/v1/users")]
    [InlineData("POST", "/api/v1/users")]
    [InlineData("GET", "/api/v1/projects")]
    public async Task A2_10_Without_a_session_the_answer_is_401_and_no_redirect(string method, string path)
    {
        foreach (var cookie in new[] { null, "__Host-session=forged", "__Host-session=" })
        {
            using var caller = cookie is null ? server.Anonymous() : server.WithCookie(cookie);

            var response = await caller.SendAsync(method, path, method == "POST" ? "{}" : null, ("Accept", "text/html,*/*;q=0.8"));

            response.ExpectProblem(HttpStatusCode.Unauthorized, "no session");
            response.HasLocation.Should().BeFalse();
        }
    }

    [Fact, Trait("Rule", "A2.10")]
    public async Task A2_10_Changed_cookie_value_is_no_session()
    {
        using var session = await server.SignInAsRootAsync();
        var cookie = session.Cookie;
        var start = cookie.IndexOf('=') + 1;
        var middle = start + (cookie.Length - start) / 2;

        foreach (var forged in new[]
                 {
                     cookie[..middle],
                     cookie[..^4],
                     cookie[..middle] + (cookie[middle] == 'A' ? 'B' : 'A') + cookie[(middle + 1)..],
                     cookie[..start] + server.Root.UserId,
                     cookie[..start] + server.Root.Username,
                 })
            (await server.WithCookie(forged).MeAsync()).Expect(HttpStatusCode.Unauthorized, "forged cookie " + forged);

        (await server.WithCookie(cookie).MeAsync()).Expect(HttpStatusCode.OK, "the unchanged cookie works");
    }

    [Fact, Trait("Rule", "A2.11")]
    public async Task A2_11_Logout_ends_this_session_also_for_copied_cookies_and_no_other()
    {
        var user = await server.CreateAccountAsync();
        using var session = await server.SignInAsync(user);
        using var other = await server.SignInAsync(user);
        var token = await server.IssueTokenAsync(user);
        using var copy = server.WithCookie(session.Cookie);
        (await copy.MeAsync()).Expect(HttpStatusCode.OK, "the copied cookie works before logout");

        (await session.PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.NoContent, "logout");

        (await server.WithCookie(session.Cookie).MeAsync()).Expect(HttpStatusCode.Unauthorized, "copied cookie after logout");
        (await session.MeAsync()).Expect(HttpStatusCode.Unauthorized, "the browser after logout");
        (await other.MeAsync()).Expect(HttpStatusCode.OK, "the other session keeps working");
        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.OK, "tokens keep working");
    }

    [Theory, Trait("Rule", "A2.13")]
    [InlineData("login")]
    [InlineData("token")]
    public async Task A2_13_Every_failed_sign_in_looks_the_same(string endpoint)
    {
        using var admin = await server.SignInAsRootAsync();
        var known = await AccountServer.CreateAccountAsync(admin);
        var disabled = await AccountServer.CreateAccountAsync(admin);
        var locked = await AccountServer.CreateAccountAsync(admin);
        (await AccountServer.UpdateAsync(admin, disabled, false, true)).Expect(HttpStatusCode.OK, "disable an account");
        await server.FailLoginsAsync(locked.Username, 5);

        Task<ApiResponse> Try(string username, string password) =>
            endpoint == "login" ? server.TryLoginAsync(username, password) : server.TryTokenAsync(username, password);

        var expected = await Try(known.Username, "wrong pass phrase");
        expected.ExpectProblem(HttpStatusCode.Unauthorized, "wrong password");
        var others = new Dictionary<string, ApiResponse>
        {
            ["unknown user"] = await Try(AccountServer.NewName(), "wrong pass phrase"),
            ["disabled, right password"] = await Try(disabled.Username, disabled.Password),
            ["disabled, wrong password"] = await Try(disabled.Username, "wrong pass phrase"),
            ["locked, right password"] = await Try(locked.Username, locked.Password),
            ["locked, wrong password"] = await Try(locked.Username, "wrong pass phrase"),
        };

        foreach (var (name, response) in others)
        {
            response.Expect(HttpStatusCode.Unauthorized, name);
            response.BodyWithoutTraceId.Should().Be(expected.BodyWithoutTraceId, name);
            response.Headers.Should().Equal(expected.Headers, name);
        }
    }

    [Fact, Trait("Rule", "A2.13"), Trait("Rule", "A2.14")]
    public async Task A2_13_Repeated_failures_look_the_same_for_known_and_unknown_names()
    {
        var known = await server.CreateAccountAsync();
        var unknown = AccountServer.NewName();

        for (var i = 1; i <= 8; i++)
        {
            var a = await server.TryLoginAsync(known.Username, "wrong pass phrase");
            var b = await server.TryLoginAsync(unknown, "wrong pass phrase");
            a.Expect(HttpStatusCode.Unauthorized, $"known name, attempt {i}");
            b.Expect(HttpStatusCode.Unauthorized, $"unknown name, attempt {i}");
            a.BodyWithoutTraceId.Should().Be(b.BodyWithoutTraceId, "attempt {0}", i);
        }
    }

    [Theory, Trait("Rule", "A2.13")]
    [InlineData("""{"username":"nul\u0000name","password":"some pass phrase"}""")]
    [InlineData("""{"username":"' OR 1=1 --","password":"some pass phrase"}""")]
    [InlineData("""{"username":"Root.Admin"}""")]
    [InlineData("""{"password":"some pass phrase"}""")]
    [InlineData("""{"username":"Root.Admin","password":null}""")]
    [InlineData("""{"username":"Root.Admin","password":["some pass phrase"]}""")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{ not json")]
    [InlineData("")]
    public async Task A2_13_Unusual_login_body_is_a_client_error(string body)
    {
        var response = await server.Anonymous().PostAsync("/api/v1/auth/login", body);

        ((int)response.Status).Should().BeOneOf([400, 401, 422], "{0}", response);
        response.ContentType.Should().Be("application/problem+json");
        response.Body.Should().NotContain("some pass phrase");
        response.SetCookies.Should().BeEmpty();
    }

    [Theory, Trait("Rule", "A2.14")]
    [InlineData("LLLLL")]
    [InlineData("TTTTT")]
    [InlineData("LTLTL")]
    [InlineData("CCCCC")]
    [InlineData("LTCCT")]
    public async Task A2_14_Five_failures_lock_sign_in_wherever_they_happen(string attempts)
    {
        var user = await server.CreateAccountAsync();
        var bystander = await server.CreateAccountAsync();
        using var session = await server.SignInAsync(user);
        var token = await server.IssueTokenAsync(user);

        for (var i = 0; i < attempts.Length; i++)
        {
            // Another spelling of the name must not get a counter of its own.
            var name = i % 2 == 0 ? user.Username : user.Username.ToUpperInvariant();
            if (attempts[i] == 'C')
                (await session.PostAsync("/api/v1/auth/change-password",
                    new { currentPassword = "wrong pass phrase", newPassword = "another pass phrase" }))
                    .ExpectFieldError("currentPassword", "wrong current password");
            else
                (attempts[i] == 'L' ? await server.TryLoginAsync(name, "wrong pass phrase") : await server.TryTokenAsync(name, "wrong pass phrase"))
                    .Expect(HttpStatusCode.Unauthorized, "wrong password");
        }

        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "login while locked");
        (await server.TryLoginAsync(user.Username.ToUpperInvariant(), user.Password)).Expect(HttpStatusCode.Unauthorized, "other spelling while locked");
        (await server.TryTokenAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "token while locked");
        (await session.MeAsync()).Expect(HttpStatusCode.OK, "an existing session keeps working");
        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.OK, "an existing token keeps working");
        (await server.TryLoginAsync(bystander.Username, bystander.Password)).Expect(HttpStatusCode.OK, "other accounts are not affected");
    }

    [Theory, Trait("Rule", "A2.14")]
    [InlineData("login")]
    [InlineData("token")]
    public async Task A2_14_Four_failures_do_not_lock_and_success_resets_the_count(string success)
    {
        var user = await server.CreateAccountAsync();

        for (var round = 0; round < 3; round++)
        {
            await server.FailLoginsAsync(user.Username, 4);
            var response = success == "login"
                ? await server.TryLoginAsync(user.Username, user.Password)
                : await server.TryTokenAsync(user.Username, user.Password);
            response.Expect(HttpStatusCode.OK, $"sign-in after four failures, round {round}");
        }
    }

    [Fact, Trait("Rule", "A2.14")]
    public async Task A2_14_Failures_sent_at_the_same_moment_are_all_counted()
    {
        var user = await server.CreateAccountAsync();

        var guesses = await HeldWrites.RunAsync(server.App, user.Username, Enumerable.Range(0, 5)
            .Select(i => (Func<Task<ApiResponse>>)(() => i % 2 == 0
                ? server.TryLoginAsync(user.Username, "parallel guess " + i)
                : server.TryTokenAsync(user.Username, "parallel guess " + i))).ToArray());

        guesses.Should().OnlyContain(g => g.Status == HttpStatusCode.Unauthorized);
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "locked after five parallel failures");
    }

    [Theory, Trait("Rule", "A2.Registration")]
    [InlineData("/api/v1/auth/register")]
    [InlineData("/api/v1/auth/signup")]
    [InlineData("/api/v1/register")]
    public async Task A2_There_is_no_self_registration(string path)
    {
        var username = AccountServer.NewName();
        const string password = "good pass phrase";

        var response = await server.Anonymous().PostAsync(path,
            new { username, email = username + "@example.com", displayName = "Somebody", password });

        response.Expect(HttpStatusCode.NotFound, "no such endpoint");
        (await server.TryLoginAsync(username, password)).Expect(HttpStatusCode.Unauthorized, "no account was created");
    }
}
