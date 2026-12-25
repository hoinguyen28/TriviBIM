using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class TokenTests(AccountServer server) : IClassFixture<AccountServer>
{
    [Fact, Trait("Rule", "A2.16"), Trait("Rule", "A2.17")]
    public async Task A2_16_Token_answer_has_the_agreed_shape_and_sets_no_cookie()
    {
        var user = await server.CreateAccountAsync();
        var now = server.App.Clock.GetUtcNow();

        var response = await server.TryTokenAsync(user.Username, user.Password);

        response.Expect(HttpStatusCode.OK, "token");
        response.SetCookies.Should().BeEmpty();
        response.Json.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("token", "tokenId", "expiresAt", "user");
        response.Json.GetProperty("expiresAt").GetDateTimeOffset().Should().BeCloseTo(now.AddDays(90), TimeSpan.FromMinutes(1));
        var profile = response.Json.GetProperty("user");
        profile.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("userId", "username", "displayName", "isAdmin");
        profile.GetProperty("userId").GetGuid().Should().Be(user.UserId);
        profile.GetProperty("username").GetString().Should().Be(user.Username);
        profile.GetProperty("displayName").GetString().Should().Be(user.DisplayName);
        profile.GetProperty("isAdmin").GetBoolean().Should().BeFalse();

        var me = await server.WithToken(response.Json.GetProperty("token").GetString()!).MeAsync();
        me.Expect(HttpStatusCode.OK, "use the token");
        me.SetCookies.Should().BeEmpty("a token request must not open a web session");
        me.Json.GetProperty("userId").GetGuid().Should().Be(user.UserId);
    }

    [Theory, Trait("Rule", "A2.16")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("101")]
    public async Task A2_16_Invalid_device_name_is_rejected(string? deviceName)
    {
        if (deviceName == "101") deviceName = new string('d', 101);
        var user = await server.CreateAccountAsync();

        var response = await server.Anonymous().PostAsync("/api/v1/auth/token",
            new { username = user.Username, password = user.Password, deviceName });

        response.ExpectFieldError("deviceName", "invalid device name");
        using var session = await server.SignInAsync(user);
        (await ListAsync(session)).Should().BeEmpty();
    }

    [Fact, Trait("Rule", "A2.16")]
    public async Task A2_16_Device_name_is_trimmed_before_its_length_is_checked()
    {
        var user = await server.CreateAccountAsync();
        var longest = "\u5bc6" + new string('d', 99);

        await server.IssueTokenAsync(user, $"  {longest}  ");

        using var session = await server.SignInAsync(user);
        (await ListAsync(session)).Single().GetProperty("deviceName").GetString().Should().Be(longest);
    }

    [Fact, Trait("Rule", "A2.18")]
    public async Task A2_18_Token_text_is_nowhere_in_the_database()
    {
        var user = await server.CreateAccountAsync();
        var token = await server.IssueTokenAsync(user);
        // Use can write too, for example the time of the last request or a log row.
        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.OK, "use the token");
        (await server.WithToken(token.Token).GetAsync("/api/v1/auth/tokens")).Expect(HttpStatusCode.OK, "use the token again");

        (await SecretScan.FindBytesAsync(server.App.ConnectionString, SecretScan.TokenSecrets(token.Token))).Should().BeEmpty();
    }

    [Fact, Trait("Rule", "A2.19")]
    public async Task A2_19_List_shows_only_own_active_tokens_without_the_token_text()
    {
        var user = await server.CreateAccountAsync();
        var stranger = await server.CreateAccountAsync();
        var before = server.App.Clock.GetUtcNow();
        var first = await server.IssueTokenAsync(user, "first");
        var second = await server.IssueTokenAsync(user, "second");
        var revoked = await server.IssueTokenAsync(user, "revoked");
        var foreign = await server.IssueTokenAsync(stranger, "foreign");
        using var session = await server.SignInAsync(user);
        (await session.DeleteAsync($"/api/v1/auth/tokens/{revoked.TokenId}")).Expect(HttpStatusCode.NoContent, "revoke one");

        foreach (var caller in new[] { session, server.WithToken(first.Token) })
        {
            var response = await caller.GetAsync("/api/v1/auth/tokens");
            response.Expect(HttpStatusCode.OK, "list tokens");
            foreach (var token in new[] { first, second, revoked, foreign })
                response.Body.Should().NotContain(token.Token);

            var items = response.Json.EnumerateArray().ToDictionary(t => t.GetProperty("tokenId").GetGuid());
            items.Keys.Should().BeEquivalentTo([first.TokenId, second.TokenId]);
            foreach (var (expected, name) in new[] { (first, "first"), (second, "second") })
            {
                var item = items[expected.TokenId];
                item.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("tokenId", "deviceName", "createdAt", "expiresAt");
                item.GetProperty("deviceName").GetString().Should().Be(name);
                item.GetProperty("createdAt").GetDateTimeOffset().Should().BeCloseTo(before, TimeSpan.FromMinutes(1));
                item.GetProperty("expiresAt").GetDateTimeOffset().Should().BeCloseTo(expected.ExpiresAt, TimeSpan.FromSeconds(1));
            }
        }
    }

    [Fact, Trait("Rule", "A2.20")]
    public async Task A2_20_Deleted_token_stops_at_once_and_others_stay()
    {
        var user = await server.CreateAccountAsync();
        var lost = await server.IssueTokenAsync(user);
        var kept = await server.IssueTokenAsync(user);
        using var session = await server.SignInAsync(user);
        using var thief = server.WithToken(lost.Token);
        (await thief.MeAsync()).Expect(HttpStatusCode.OK, "the token works before");

        (await session.DeleteAsync($"/api/v1/auth/tokens/{lost.TokenId}")).Expect(HttpStatusCode.NoContent, "delete");

        (await thief.MeAsync()).Expect(HttpStatusCode.Unauthorized, "the token stopped");
        (await server.WithToken(kept.Token).MeAsync()).Expect(HttpStatusCode.OK, "the other token stays");
        (await session.MeAsync()).Expect(HttpStatusCode.OK, "the web session stays");
    }

    [Theory, Trait("Rule", "A2.20")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A2_20_Tokens_of_others_and_unknown_ids_are_404(bool callerIsAdmin)
    {
        var owner = await server.CreateAccountAsync();
        var caller = await server.CreateAccountAsync(callerIsAdmin);
        var token = await server.IssueTokenAsync(owner);
        var own = await server.IssueTokenAsync(caller);

        foreach (var client in new[] { await server.SignInAsync(caller), server.WithToken(own.Token) })
        {
            var foreign = await client.DeleteAsync($"/api/v1/auth/tokens/{token.TokenId}");
            var unknownId = Guid.NewGuid();
            var unknown = await client.DeleteAsync($"/api/v1/auth/tokens/{unknownId}");
            foreign.ExpectProblem(HttpStatusCode.NotFound, "token of another user");
            unknown.ExpectProblem(HttpStatusCode.NotFound, "unknown id");
            foreign.BodyWithoutTraceId.Replace(token.TokenId.ToString(), "id").Should().Be(
                unknown.BodyWithoutTraceId.Replace(unknownId.ToString(), "id"), "the answer must not show that the id exists");
            (await client.DeleteAsync("/api/v1/auth/tokens/not-an-id")).Expect(HttpStatusCode.NotFound, "no id at all");
        }

        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.OK, "the owner's token still works");
    }

    [Fact, Trait("Rule", "A2.21")]
    public async Task A2_21_Logout_with_a_token_revokes_only_that_token()
    {
        var user = await server.CreateAccountAsync();
        var token = await server.IssueTokenAsync(user);
        var other = await server.IssueTokenAsync(user);
        using var session = await server.SignInAsync(user);

        (await server.WithToken(token.Token).PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.NoContent, "logout");

        (await server.WithToken(token.Token).MeAsync()).Expect(HttpStatusCode.Unauthorized, "the token was revoked");
        (await server.WithToken(other.Token).MeAsync()).Expect(HttpStatusCode.OK, "the other token stays");
        (await session.MeAsync()).Expect(HttpStatusCode.OK, "the web session stays");
        (await ListAsync(session)).Select(t => t.GetProperty("tokenId").GetGuid()).Should().Equal(other.TokenId);
    }

    [Theory, Trait("Rule", "A2.22")]
    [InlineData(true, false)]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public async Task A2_22_Token_cannot_administer_or_change_a_password(bool isAdmin, bool withAdminCookie)
    {
        using var root = await server.SignInAsRootAsync();
        var owner = await AccountServer.CreateAccountAsync(root, isAdmin);
        var target = await AccountServer.CreateAccountAsync(root);
        var token = await server.IssueTokenAsync(owner);
        using var addIn = server.WithToken(token.Token, withAdminCookie ? root.Cookie : null);
        var before = (await root.GetAsync("/api/v1/users")).Body;
        var requests = AccountAdministration.Requests(target.UserId)
            .Append(("POST", "/api/v1/auth/change-password",
                new { currentPassword = owner.Password, newPassword = "another pass phrase" }));

        var wrong = new List<string>();
        foreach (var (method, path, body) in requests)
            foreach (var csrf in new[] { null, "1" })
            {
                addIn.Csrf = csrf;
                var response = await addIn.SendAsync(method, path, body);
                if (response.Status != HttpStatusCode.Forbidden || response.ContentType != "application/problem+json")
                    wrong.Add(response.ToString());
            }

        wrong.Should().BeEmpty();
        (await root.GetAsync("/api/v1/users")).Body.Should().Be(before);
        (await server.TryLoginAsync(owner.Username, owner.Password)).Expect(HttpStatusCode.OK, "the owner's password did not change");
        (await server.TryLoginAsync(target.Username, target.Password)).Expect(HttpStatusCode.OK, "the target's password did not change");
        (await addIn.MeAsync()).Expect(HttpStatusCode.OK, "the token itself is still good");
    }

    [Theory, Trait("Rule", "A2.23")]
    [InlineData("garbage")]
    [InlineData("truncated")]
    [InlineData("changed")]
    [InlineData("extended")]
    [InlineData("token id")]
    [InlineData("cookie value")]
    [InlineData("revoked")]
    public async Task A2_23_Bad_token_is_401_even_with_a_valid_session(string kind)
    {
        using var session = await server.SignInAsRootAsync();
        var good = await server.IssueTokenAsync(server.Root);
        var middle = good.Token.Length / 2;
        var bad = kind switch
        {
            "garbage" => "not-a-token",
            "truncated" => good.Token[..^4],
            "changed" => good.Token[..middle] + (good.Token[middle] == 'a' ? 'b' : 'a') + good.Token[(middle + 1)..],
            "extended" => good.Token + "aaaa",
            "token id" => good.TokenId.ToString(),
            "cookie value" => session.Cookie[(session.Cookie.IndexOf('=') + 1)..],
            _ => good.Token,
        };
        if (kind == "revoked")
            (await session.DeleteAsync($"/api/v1/auth/tokens/{good.TokenId}")).Expect(HttpStatusCode.NoContent, "revoke");

        foreach (var cookie in new[] { null, session.Cookie })
        {
            using var caller = server.WithToken(bad, cookie);
            foreach (var csrf in new[] { null, "1" })
            {
                caller.Csrf = csrf;
                (await caller.MeAsync()).ExpectProblem(HttpStatusCode.Unauthorized, kind);
                (await caller.GetAsync("/api/v1/users")).Expect(HttpStatusCode.Unauthorized, kind);
                (await caller.GetAsync("/api/v1/auth/tokens")).Expect(HttpStatusCode.Unauthorized, kind);
            }
            (await caller.PostAsync("/api/v1/auth/logout")).Expect(HttpStatusCode.Unauthorized, kind);
        }

        (await session.MeAsync()).Expect(HttpStatusCode.OK, "the session was not touched");
    }

    [Fact, Trait("Rule", "A2.23"), Trait("Rule", "A2.17")]
    public async Task A2_23_Token_decides_who_calls_when_a_cookie_is_sent_too()
    {
        var user = await server.CreateAccountAsync();
        var token = await server.IssueTokenAsync(user);
        using var root = await server.SignInAsRootAsync();

        var me = await server.WithToken(token.Token, root.Cookie).MeAsync();

        me.Expect(HttpStatusCode.OK, "both are valid");
        me.Json.GetProperty("userId").GetGuid().Should().Be(user.UserId);
    }

    [Fact, Trait("Rule", "A2.17")]
    public async Task A2_17_Token_outside_the_authorization_header_is_ignored()
    {
        var token = await server.IssueTokenAsync(server.Root);
        using var session = await server.SignInAsRootAsync();
        var cookieName = session.Cookie[..session.Cookie.IndexOf('=')];

        (await server.Anonymous().GetAsync("/api/v1/auth/me?access_token=" + Uri.EscapeDataString(token.Token)))
            .Expect(HttpStatusCode.Unauthorized, "token in the address");
        (await server.WithCookie($"{cookieName}={token.Token}").MeAsync()).Expect(HttpStatusCode.Unauthorized, "token as cookie");
    }

    private static async Task<List<System.Text.Json.JsonElement>> ListAsync(ApiCaller caller)
    {
        var response = await caller.GetAsync("/api/v1/auth/tokens");
        response.Expect(HttpStatusCode.OK, "list tokens");
        return response.Json.EnumerateArray().ToList();
    }
}
