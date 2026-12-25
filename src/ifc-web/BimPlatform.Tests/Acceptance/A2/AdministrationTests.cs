using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class AdministrationTests(AccountServer server) : IClassFixture<AccountServer>
{
    private static readonly string[] ItemFields = ["userId", "username", "displayName", "isAdmin", "isDisabled"];

    [Fact, Trait("Rule", "A2.Administration")]
    public async Task A2_25_to_28_Only_signed_in_administrators_have_access()
    {
        using var root = await server.SignInAsRootAsync();
        var user = await AccountServer.CreateAccountAsync(root);
        using var session = await server.SignInAsync(user);
        using var anonymous = server.Anonymous();
        var before = (await root.GetAsync("/api/v1/users")).Body;

        var wrong = new List<string>();
        foreach (var (method, path, body) in AccountAdministration.Requests(user.UserId))
        {
            var denied = await anonymous.SendAsync(method, path, body);
            if (denied.Status != HttpStatusCode.Unauthorized || denied.HasLocation) wrong.Add("not signed in: " + denied);
            var forbidden = await session.SendAsync(method, path, body);
            if (forbidden.Status != HttpStatusCode.Forbidden || forbidden.HasLocation) wrong.Add("no administrator: " + forbidden);
        }

        wrong.Should().BeEmpty();
        (await root.GetAsync("/api/v1/users")).Body.Should().Be(before);
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "the password did not change");
    }

    [Fact, Trait("Rule", "A2.25")]
    public async Task A2_25_List_is_ordered_and_has_only_the_agreed_fields()
    {
        using var admin = await server.SignInAsRootAsync();
        var prefix = AccountServer.NewName("order") + ".";
        foreach (var letter in new[] { "m", "c", "z", "a", "k" })
            await AccountServer.CreateAccountAsync(admin, username: prefix + letter);

        var users = await AccountServer.ListUsersAsync(admin);

        foreach (var user in users)
            user.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(ItemFields);
        users.Select(u => u.GetProperty("username").GetString()!).Where(n => n.StartsWith(prefix)).Select(n => n[^1..])
            .Should().Equal("a", "c", "k", "m", "z");
        var root = users.Single(u => u.GetProperty("userId").GetGuid() == server.Root.UserId);
        root.GetProperty("username").GetString().Should().Be(server.Root.Username);
        root.GetProperty("isAdmin").GetBoolean().Should().BeTrue();
        root.GetProperty("isDisabled").GetBoolean().Should().BeFalse();
    }

    [Theory, Trait("Rule", "A2.26")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A2_26_Created_account_has_the_item_shape_and_can_sign_in(bool isAdmin)
    {
        using var admin = await server.SignInAsRootAsync();
        var username = AccountServer.NewName("New");

        var response = await admin.PostAsync("/api/v1/users",
            new { username, displayName = "New \u00c9 user", password = "good pass phrase", isAdmin });

        response.Expect(HttpStatusCode.Created, "create");
        ExpectItem(response.Json, username, "New \u00c9 user", isAdmin, isDisabled: false);
        var listed = await AccountServer.FindUserAsync(admin, response.Json.GetProperty("userId").GetGuid());
        ExpectItem(listed, username, "New \u00c9 user", isAdmin, isDisabled: false);
        using var session = await server.SignInAsync(username, "good pass phrase");
        (await session.GetAsync("/api/v1/users")).Expect(isAdmin ? HttpStatusCode.OK : HttpStatusCode.Forbidden, "administrator right");
    }

    [Fact, Trait("Rule", "A2.26")]
    public async Task A2_26_Existing_name_is_409_and_keeps_the_account()
    {
        using var admin = await server.SignInAsRootAsync();
        var user = await AccountServer.CreateAccountAsync(admin);

        var response = await admin.PostAsync("/api/v1/users",
            new { username = user.Username, displayName = "Taken over", password = "other pass phrase", isAdmin = true });

        response.ExpectProblem(HttpStatusCode.Conflict, "existing name");
        ExpectItem(await AccountServer.FindUserAsync(admin, user.UserId), user.Username, user.DisplayName, false, false);
        (await server.TryLoginAsync(user.Username, "other pass phrase")).Expect(HttpStatusCode.Unauthorized, "the password did not change");
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "the old password still works");
    }

    [Fact, Trait("Rule", "A2.27")]
    public async Task A2_27_Update_returns_and_stores_the_item()
    {
        using var admin = await server.SignInAsRootAsync();
        var user = await AccountServer.CreateAccountAsync(admin);
        using var session = await server.SignInAsync(user);

        var response = await admin.PutAsync($"/api/v1/users/{user.UserId}",
            new { displayName = "Renamed", isAdmin = true, isDisabled = false });

        response.Expect(HttpStatusCode.OK, "update");
        ExpectItem(response.Json, user.Username, "Renamed", true, false);
        response.Json.GetProperty("userId").GetGuid().Should().Be(user.UserId);
        ExpectItem(await AccountServer.FindUserAsync(admin, user.UserId), user.Username, "Renamed", true, false);
        var login = await server.TryLoginAsync(user.Username, user.Password);
        login.Expect(HttpStatusCode.OK, "the password stays");
        login.Json.GetProperty("displayName").GetString().Should().Be("Renamed");

        (await admin.PutAsync($"/api/v1/users/{Guid.NewGuid()}", new { displayName = "X", isAdmin = false, isDisabled = false }))
            .ExpectProblem(HttpStatusCode.NotFound, "unknown id");
    }

    [Theory, Trait("Rule", "A2.27")]
    [InlineData("displayName", false)]
    [InlineData("isAdmin", false)]
    [InlineData("isDisabled", false)]
    [InlineData("displayName", true)]
    [InlineData("isAdmin", true)]
    [InlineData("isDisabled", true)]
    public async Task A2_27_Every_field_is_required(string field, bool sendNull)
    {
        using var admin = await server.SignInAsRootAsync();
        // An administrator, so that a missing isAdmin read as false would be visible.
        var user = await AccountServer.CreateAccountAsync(admin, isAdmin: true);
        var body = new Dictionary<string, object?> { ["displayName"] = "Changed", ["isAdmin"] = true, ["isDisabled"] = false };
        body.Remove(field);
        if (sendNull) body[field] = null;

        (await admin.PutAsync($"/api/v1/users/{user.UserId}", body)).ExpectFieldError(field, "missing field");

        ExpectItem(await AccountServer.FindUserAsync(admin, user.UserId), user.Username, user.DisplayName, true, false);
    }

    [Theory, Trait("Rule", "A2.30")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A2_30_Disabling_is_immediate_and_old_sign_ins_never_come_back(bool usedWhileDisabled)
    {
        using var admin = await server.SignInAsRootAsync();
        var user = await AccountServer.CreateAccountAsync(admin);
        using var session = await server.SignInAsync(user);
        var token = await server.IssueTokenAsync(user);
        using var addIn = server.WithToken(token.Token);
        (await session.MeAsync()).Expect(HttpStatusCode.OK, "session before");
        (await addIn.MeAsync()).Expect(HttpStatusCode.OK, "token before");

        var disabled = await AccountServer.UpdateAsync(admin, user, false, isDisabled: true);
        disabled.Expect(HttpStatusCode.OK, "disable");
        disabled.Json.GetProperty("isDisabled").GetBoolean().Should().BeTrue();
        if (usedWhileDisabled)
        {
            (await session.MeAsync()).Expect(HttpStatusCode.Unauthorized, "session of a disabled account");
            (await addIn.MeAsync()).Expect(HttpStatusCode.Unauthorized, "token of a disabled account");
            (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "login of a disabled account");
            (await server.TryTokenAsync(user.Username, user.Password)).Expect(HttpStatusCode.Unauthorized, "token for a disabled account");
        }
        (await AccountServer.UpdateAsync(admin, user, false, isDisabled: false)).Expect(HttpStatusCode.OK, "enable again");

        (await server.WithCookie(session.Cookie).MeAsync()).Expect(HttpStatusCode.Unauthorized, "the old session stays invalid");
        (await addIn.MeAsync()).Expect(HttpStatusCode.Unauthorized, "the old token stays invalid");
        using var again = await server.SignInAsync(user);
        var tokens = await again.GetAsync("/api/v1/auth/tokens");
        tokens.Expect(HttpStatusCode.OK, "list tokens");
        tokens.Json.GetArrayLength().Should().Be(0, "the old token is not active");
    }

    [Fact, Trait("Rule", "A2.30")]
    public async Task A2_30_Removed_administrator_right_ends_on_the_next_request()
    {
        using var root = await server.SignInAsRootAsync();
        var former = await AccountServer.CreateAccountAsync(root, isAdmin: true);
        using var session = await server.SignInAsync(former);
        var token = await server.IssueTokenAsync(former);
        (await session.GetAsync("/api/v1/users")).Expect(HttpStatusCode.OK, "administrator before");

        (await AccountServer.UpdateAsync(root, former, isAdmin: false, isDisabled: false)).Expect(HttpStatusCode.OK, "remove the right");

        foreach (var (method, path, body) in AccountAdministration.Requests(server.Root.UserId))
            (await session.SendAsync(method, path, body)).Expect(HttpStatusCode.Forbidden, "no administrator any more");
        foreach (var caller in new[] { session, server.WithToken(token.Token) })
        {
            var me = await caller.MeAsync();
            me.Expect(HttpStatusCode.OK, "the account itself is still enabled");
            me.Json.GetProperty("isAdmin").GetBoolean().Should().BeFalse();
        }
    }

    private static void ExpectItem(JsonElement item, string username, string displayName, bool isAdmin, bool isDisabled)
    {
        item.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(ItemFields);
        item.GetProperty("userId").GetGuid().Should().NotBeEmpty();
        item.GetProperty("username").GetString().Should().Be(username);
        item.GetProperty("displayName").GetString().Should().Be(displayName);
        item.GetProperty("isAdmin").GetBoolean().Should().Be(isAdmin);
        item.GetProperty("isDisabled").GetBoolean().Should().Be(isDisabled);
    }
}
