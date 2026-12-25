using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

/// <summary>The order of the checks (rule 15) and the endpoints that ignore a bearer token (rule 23).</summary>
public sealed class ReviewCheckOrderTests(AccountServer server) : IClassFixture<AccountServer>
{
    private static readonly string?[] Headers = [null, "1"];

    [Theory, Trait("Rule", "A2.15")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task A2_15_Unknown_path_is_404_before_every_other_check(string method)
    {
        var user = await server.CreateAccountAsync();
        using var session = await server.SignInAsync(user);
        using var anonymous = server.Anonymous();
        using var badToken = server.WithToken("not-a-token");

        foreach (var caller in new[] { anonymous, session, badToken })
        foreach (var header in Headers)
        {
            caller.Csrf = header;
            foreach (var path in new[] { "/api/v1/nothing", "/api/v1/auth/nothing", "/api/v1/users/not-a-guid", "/api/nothing" })
                (await caller.SendAsync(method, path)).ExpectProblem(HttpStatusCode.NotFound, $"unknown path, X-CSRF '{header}'");
        }
    }

    [Fact, Trait("Rule", "A2.15")]
    public async Task A2_15_Missing_sign_in_is_401_before_the_header_is_checked()
    {
        using var anonymous = server.Anonymous();
        using var badToken = server.WithToken("not-a-token");

        foreach (var caller in new[] { anonymous, badToken })
        foreach (var header in Headers)
        {
            caller.Csrf = header;
            foreach (var (method, path) in Known())
                (await caller.SendAsync(method, path, method == "DELETE" ? null : "{}"))
                    .ExpectProblem(HttpStatusCode.Unauthorized, $"not signed in, X-CSRF '{header}'");
        }
    }

    [Fact, Trait("Rule", "A2.15"), Trait("Rule", "A2.22")]
    public async Task A2_15_Missing_right_and_missing_header_are_403_before_the_request_is_read()
    {
        var user = await server.CreateAccountAsync();
        using var member = await server.SignInAsync(user);
        using var addIn = server.WithToken((await server.IssueTokenAsync(server.Root)).Token);
        using var admin = await server.SignInAsRootAsync();

        foreach (var header in Headers)
        {
            member.Csrf = addIn.Csrf = header;
            foreach (var (method, path) in Known().Where(k => k.Path.StartsWith("/api/v1/users")))
            {
                (await member.SendAsync(method, path, "{ broken")).ExpectProblem(HttpStatusCode.Forbidden, $"no right, X-CSRF '{header}'");
                (await addIn.SendAsync(method, path, "{ broken")).ExpectProblem(HttpStatusCode.Forbidden, $"token, X-CSRF '{header}'");
            }
        }

        admin.Csrf = null;
        foreach (var (method, path) in Known())
            (await admin.SendAsync(method, path, method == "DELETE" ? null : "{ broken"))
                .ExpectProblem(HttpStatusCode.Forbidden, "no header, although the id or the body is wrong too");
    }

    private static (string Method, string Path)[] Known() =>
    [
        ("POST", "/api/v1/auth/logout"),
        ("POST", "/api/v1/auth/change-password"),
        ("DELETE", $"/api/v1/auth/tokens/{Guid.NewGuid()}"),
        ("POST", "/api/v1/users"),
        ("PUT", $"/api/v1/users/{Guid.NewGuid()}"),
        ("POST", $"/api/v1/users/{Guid.NewGuid()}/reset-password"),
        ("POST", "/api/v1/projects"),
        ("PUT", $"/api/v1/projects/{Guid.NewGuid()}"),
        ("DELETE", $"/api/v1/projects/{Guid.NewGuid()}"),
    ];

    [Theory, Trait("Rule", "A2.15")]
    [InlineData("login")]
    [InlineData("token")]
    public async Task A2_15_Sign_in_checks_the_header_before_the_body(string endpoint)
    {
        using var caller = server.Anonymous();
        caller.Csrf = null;

        foreach (var body in new[] { "{ broken", "{}", "" })
            (await caller.PostAsync("/api/v1/auth/" + endpoint, body)).ExpectProblem(HttpStatusCode.Forbidden, "no header");
    }

    [Theory, Trait("Rule", "A2.23")]
    [InlineData("login", true)]
    [InlineData("login", false)]
    [InlineData("token", true)]
    [InlineData("token", false)]
    public async Task A2_23_Sign_in_with_the_header_works_whatever_the_bearer_token_is(string endpoint, bool validToken)
    {
        var user = await server.CreateAccountAsync();
        using var caller = server.WithToken(validToken ? (await server.IssueTokenAsync(server.Root)).Token : "not-a-token");
        caller.Csrf = "1";

        var response = await SignInAsync(caller, endpoint, user);

        response.Expect(HttpStatusCode.OK, "the bearer token is ignored");
        var profile = endpoint == "login" ? response.Json : response.Json.GetProperty("user");
        profile.GetProperty("userId").GetGuid().Should().Be(user.UserId);
    }

    [Theory, Trait("Rule", "A2.23"), Trait("Rule", "A2.15")]
    [InlineData("login", true)]
    [InlineData("login", false)]
    [InlineData("token", true)]
    [InlineData("token", false)]
    public async Task A2_23_Bearer_token_does_not_replace_the_header_at_sign_in(string endpoint, bool validToken)
    {
        var user = await server.CreateAccountAsync();
        using var caller = server.WithToken(validToken ? (await server.IssueTokenAsync(server.Root)).Token : "not-a-token");

        var response = await SignInAsync(caller, endpoint, user);

        response.ExpectProblem(HttpStatusCode.Forbidden, "sign-in ignores the bearer token, so the X-CSRF header is still needed");
        response.SetCookies.Should().BeEmpty();
    }

    [Fact, Trait("Rule", "A2.23")]
    public async Task A2_23_Health_ignores_the_bearer_token()
    {
        foreach (var token in new[] { "not-a-token", "", (await server.IssueTokenAsync(server.Root)).Token })
            (await server.WithToken(token).GetAsync("/health")).Expect(HttpStatusCode.OK, "health is public");
    }

    [Fact, Trait("Rule", "A2.21")]
    public async Task A2_21_Logout_without_a_sign_in_is_401()
    {
        var user = await server.CreateAccountAsync();
        using var session = await server.SignInAsync(user);
        var token = await server.IssueTokenAsync(user);

        (await server.Anonymous().PostAsync("/api/v1/auth/logout")).ExpectProblem(HttpStatusCode.Unauthorized, "nothing sent");
        (await session.PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.NoContent, "first logout");
        (await server.WithCookie(session.Cookie).PostAsync("/api/v1/auth/logout")).ExpectProblem(HttpStatusCode.Unauthorized, "ended session");
        (await server.WithToken(token.Token).PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.NoContent, "logout with the token");
        (await server.WithToken(token.Token).PostAsync("/api/v1/auth/logout")).ExpectProblem(HttpStatusCode.Unauthorized, "revoked token");
    }

    private static Task<ApiResponse> SignInAsync(ApiCaller caller, string endpoint, Account user) =>
        caller.PostAsync("/api/v1/auth/" + endpoint, new { username = user.Username, password = user.Password, deviceName = "device" });
}
