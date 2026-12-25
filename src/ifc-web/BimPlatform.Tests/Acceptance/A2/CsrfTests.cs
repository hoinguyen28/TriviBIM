using System.Net;
using System.Text;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class CsrfTests(AccountServer server) : IClassFixture<AccountServer>
{
    private const string NewPassword = "changed by an attack";

    private static List<(string Method, string Path, object? Body)> ChangingRequests(Account victim, IssuedToken token, string newName) =>
    [
        ("POST", "/api/v1/auth/logout", null),
        ("DELETE", $"/api/v1/auth/tokens/{token.TokenId}", null),
        ("POST", "/api/v1/auth/change-password", new { currentPassword = victim.Password, newPassword = NewPassword }),
        ("POST", "/api/v1/users", new { username = newName, displayName = "New", password = NewPassword, isAdmin = true }),
        ("PUT", $"/api/v1/users/{victim.UserId}", new { displayName = "Changed", isAdmin = true, isDisabled = false }),
        ("POST", $"/api/v1/users/{victim.UserId}/reset-password", new { newPassword = NewPassword }),
    ];

    public static TheoryData<string?> WrongHeaders => new() { null, "", "0", "2", "true", "01", "11", "1,1", "0,1", "1;", "\"1\"" };

    [Theory, Trait("Rule", "A2.15")]
    [MemberData(nameof(WrongHeaders))]
    public async Task A2_15_Changing_requests_with_a_session_need_the_exact_header(string? header)
    {
        var victim = await server.CreateAccountAsync(isAdmin: true);
        using var session = await server.SignInAsync(victim);
        var token = await server.IssueTokenAsync(victim);
        var newName = AccountServer.NewName("forged");

        session.Csrf = header;
        foreach (var (method, path, body) in ChangingRequests(victim, token, newName))
            (await session.SendAsync(method, path, body)).ExpectProblem(HttpStatusCode.Forbidden, $"X-CSRF is '{header}'");

        await ExpectUnchangedAsync(session, victim, token, newName);
    }

    [Fact, Trait("Rule", "A2.15")]
    public async Task A2_15_Header_cannot_be_replaced_or_avoided()
    {
        var victim = await server.CreateAccountAsync(isAdmin: true);
        using var session = await server.SignInAsync(victim);
        var token = await server.IssueTokenAsync(victim);
        var newName = AccountServer.NewName("forged");
        session.Csrf = null;

        foreach (var (method, path, body) in ChangingRequests(victim, token, newName))
        {
            (await session.SendAsync(method, path + "?X-CSRF=1", body)).Expect(HttpStatusCode.Forbidden, "query instead of header");
            (await session.SendAsync(method, path, body, ("X_CSRF", "1"))).Expect(HttpStatusCode.Forbidden, "another header name");
            (await session.SendAsync(method, path, body, ("X-CSRF", "0"), ("X-CSRF", "1"))).Expect(HttpStatusCode.Forbidden, "two headers");
            (await session.SendAsync(method, path, body, ("Authorization", "Basic dXNlcjpwYXNz"))).Expect(HttpStatusCode.Forbidden, "another scheme");
            (await session.SendAsync(method, path.Replace("/api/v1", "/API/V1"), body)).Expect(HttpStatusCode.Forbidden, "path in upper case");
            (await session.SendAsync(method, path + "/", body)).Expect(HttpStatusCode.Forbidden, "path with a slash at the end");
            foreach (var authorization in new[] { "Bearer", "Bearer ", "Bearer x", "bearer x" })
            {
                var response = await session.SendAsync(method, path, body, ("Authorization", authorization));
                response.Status.Should().BeOneOf([HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized],
                    "a bad bearer value '{0}' does not free the cookie from the check: {1}", authorization, response);
            }
        }

        await ExpectUnchangedAsync(session, victim, token, newName);
    }

    private async Task ExpectUnchangedAsync(ApiCaller session, Account victim, IssuedToken token, string newName)
    {
        session.Csrf = null;
        (await session.MeAsync()).Expect(HttpStatusCode.OK, "GET needs no header and the session still exists");
        (await session.GetAsync("/api/v1/auth/tokens")).Expect(HttpStatusCode.OK, "GET needs no header");
        var users = await AccountServer.ListUsersAsync(session);
        users.Should().NotContain(u => u.GetProperty("username").GetString() == newName);
        users.Single(u => u.GetProperty("userId").GetGuid() == victim.UserId)
            .GetProperty("displayName").GetString().Should().Be(victim.DisplayName);
        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.OK, "the token was not revoked");
        (await server.TryLoginAsync(victim.Username, victim.Password)).Expect(HttpStatusCode.OK, "the password did not change");
    }

    [Theory, Trait("Rule", "A2.15")]
    [InlineData("login")]
    [InlineData("token")]
    public async Task A2_15_Sign_in_needs_the_header_too(string endpoint)
    {
        var user = await server.CreateAccountAsync();
        using var caller = server.Anonymous();
        var body = new { username = user.Username, password = user.Password, deviceName = "forged device" };

        foreach (var header in new[] { null, "", "0", "true" })
        {
            caller.Csrf = header;
            var response = await caller.PostAsync("/api/v1/auth/" + endpoint, body);
            response.ExpectProblem(HttpStatusCode.Forbidden, $"X-CSRF is '{header}'");
            response.SetCookies.Should().BeEmpty();
        }

        using var session = await server.SignInAsync(user);
        var tokens = await session.GetAsync("/api/v1/auth/tokens");
        tokens.Expect(HttpStatusCode.OK, "list tokens");
        tokens.Json.GetArrayLength().Should().Be(0, "no token was issued");
    }

    [Fact, Trait("Rule", "A2.15"), Trait("Rule", "A2.14")]
    public async Task A2_15_Sign_in_attempts_without_the_header_cannot_lock_an_account()
    {
        var user = await server.CreateAccountAsync();
        using var caller = server.Anonymous();
        caller.Csrf = null;

        for (var i = 0; i < 6; i++)
            (await caller.PostAsync("/api/v1/auth/" + (i % 2 == 0 ? "login" : "token"),
                    new { username = user.Username, password = "wrong pass phrase", deviceName = "d" }))
                .Expect(HttpStatusCode.Forbidden, "no header");

        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "nothing was counted");
    }

    [Theory, Trait("Rule", "A2.15")]
    [InlineData("application/x-www-form-urlencoded", "username=Root.Admin&password=root+admin+pass+phrase+1&X-CSRF=1")]
    [InlineData("text/plain", """{"username":"Root.Admin","password":"root admin pass phrase 1"}""")]
    public async Task A2_15_Content_a_form_on_another_site_can_send_does_not_sign_in(string contentType, string body)
    {
        using var client = server.App.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, contentType);

        using var response = await client.PostAsync("/api/v1/auth/login", content);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        response.Headers.Contains("Set-Cookie").Should().BeFalse();
    }

    [Fact, Trait("Rule", "A2.15"), Trait("Rule", "A2.17")]
    public async Task A2_17_Bearer_requests_need_no_header()
    {
        var user = await server.CreateAccountAsync();
        var first = await server.IssueTokenAsync(user);
        var second = await server.IssueTokenAsync(user);
        using var addIn = server.WithToken(first.Token);

        (await addIn.DeleteAsync($"/api/v1/auth/tokens/{second.TokenId}")).Expect(HttpStatusCode.NoContent, "DELETE with a token");
        (await addIn.PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.NoContent, "POST with a token");
    }
}
