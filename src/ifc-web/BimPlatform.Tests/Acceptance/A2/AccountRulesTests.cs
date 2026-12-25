using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class AccountRulesTests(AccountServer server) : IClassFixture<AccountServer>
{
    private const string GoodPassword = "good pass phrase";

    public static TheoryData<string> InvalidNames => new()
    {
        "", "ab", "   ", new string('a', 65), "with space", " leading", "trailing ", "line\n", "line\r\n", "tab\tname",
        "sl/ash", "back\\slash", "plus+sign", "semi;colon", "quote'd", "<script>", "caf\u00e9", "\u0430dmin", "\uff41dmin",
        "\u212aelvin", "digit\u0661", "zero\u200bwidth", "nul\0name",
    };

    [Theory, Trait("Rule", "A2.4")]
    [MemberData(nameof(InvalidNames))]
    public async Task A2_4_Invalid_user_name_is_rejected(string username)
    {
        using var admin = await server.SignInAsRootAsync();
        var before = (await AccountServer.ListUsersAsync(admin)).Count;

        var response = await admin.PostAsync("/api/v1/users", User(username));

        response.ExpectFieldError("username", "invalid user name");
        (await AccountServer.ListUsersAsync(admin)).Should().HaveCount(before);
    }

    [Theory, Trait("Rule", "A2.4")]
    [InlineData("a.B")]
    [InlineData("@_-")]
    [InlineData("Az09._-@x")]
    [InlineData("a234567890123456789012345678901234567890123456789012345678901234")]
    public async Task A2_4_Valid_user_name_is_accepted(string username)
    {
        await server.CreateAccountAsync(username: username, password: GoodPassword);

        (await server.TryLoginAsync(username, GoodPassword)).Expect(HttpStatusCode.OK, "sign in");
    }

    [Fact, Trait("Rule", "A2.4")]
    public async Task A2_4_Names_are_unique_and_sign_in_works_without_regard_to_case()
    {
        using var admin = await server.SignInAsRootAsync();
        // The letter i shows case rules that depend on the culture.
        var user = await AccountServer.CreateAccountAsync(admin, username: AccountServer.NewName("MiXiI"));

        foreach (var variant in new[] { user.Username, user.Username.ToUpperInvariant(), user.Username.ToLowerInvariant() })
        {
            (await admin.PostAsync("/api/v1/users", User(variant))).ExpectProblem(HttpStatusCode.Conflict, "the name exists: " + variant);
            var login = await server.TryLoginAsync(variant, user.Password);
            login.Expect(HttpStatusCode.OK, "sign in as " + variant);
            login.Json.GetProperty("userId").GetGuid().Should().Be(user.UserId);
            login.Json.GetProperty("username").GetString().Should().Be(user.Username);
            (await server.TryTokenAsync(variant, user.Password)).Expect(HttpStatusCode.OK, "token for " + variant);
        }
    }

    [Fact, Trait("Rule", "A2.4"), Trait("Rule", "A2.26")]
    public async Task A2_4_Same_name_created_many_times_at_once_gives_one_account()
    {
        using var admin = await server.SignInAsRootAsync();
        var name = AccountServer.NewName("race");

        var responses = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(i => admin.PostAsync("/api/v1/users", User(i % 2 == 0 ? name : name.ToUpperInvariant()))));

        responses.Select(r => r.Status).Should().OnlyContain(s => s == HttpStatusCode.Created || s == HttpStatusCode.Conflict);
        responses.Count(r => r.Status == HttpStatusCode.Created).Should().Be(1);
        (await AccountServer.ListUsersAsync(admin))
            .Count(u => name.Equals(u.GetProperty("username").GetString(), StringComparison.OrdinalIgnoreCase)).Should().Be(1);
    }

    [Theory, Trait("Rule", "A2.5")]
    [InlineData("create", "password")]
    [InlineData("reset", "newPassword")]
    [InlineData("change", "newPassword")]
    public async Task A2_5_Invalid_new_password_is_rejected_everywhere(string where, string field)
    {
        using var admin = await server.SignInAsRootAsync();
        var user = await AccountServer.CreateAccountAsync(admin, username: AccountServer.NewName("Rules"));
        using var session = await server.SignInAsync(user);
        var newName = AccountServer.NewName("Rules");
        var ownName = where == "create" ? newName : user.Username;

        string?[] invalid = ["", "nine char", new string('x', 129), ownName, ownName.ToUpperInvariant(), ownName.ToLowerInvariant(), null];
        foreach (var password in invalid)
        {
            var response = where switch
            {
                "create" => await admin.PostAsync("/api/v1/users", User(newName, password)),
                "reset" => await admin.PostAsync($"/api/v1/users/{user.UserId}/reset-password", new { newPassword = password }),
                _ => await session.PostAsync("/api/v1/auth/change-password",
                    new { currentPassword = user.Password, newPassword = password }),
            };
            response.ExpectFieldError(field, $"{where} with the invalid password '{password}'");
        }

        (await session.MeAsync()).Expect(HttpStatusCode.OK, "a rejected password change ends no session");
        (await server.TryLoginAsync(user.Username, user.Password)).Expect(HttpStatusCode.OK, "the old password still works");
    }

    public static TheoryData<string> ValidPasswords => new()
    {
        "ten chars!",
        "          ",
        "  outer spaces  ",
        "\ttab and new line\r\n",
        "\u5bc6\u7801\u5bc6\u7801\u5bc6\u7801\u5bc6\u7801\u5bc6\u7801",
        "nul\0inside the pass phrase",
        new('q', 128),
    };

    [Theory, Trait("Rule", "A2.5")]
    [MemberData(nameof(ValidPasswords))]
    public async Task A2_5_Valid_password_works_exactly_as_given(string password)
    {
        var user = await server.CreateAccountAsync(password: password);

        (await server.TryLoginAsync(user.Username, password)).Expect(HttpStatusCode.OK, "sign in with the exact password");
        // Also shows hash functions that stop at a NUL or after 72 bytes.
        foreach (var similar in new[] { password.Trim(), password[..^1], password + " ", password[..^1] + "Z" }.Where(p => p != password && p.Length > 0))
            (await server.TryLoginAsync(user.Username, similar)).Expect(HttpStatusCode.Unauthorized, "sign in with a similar password");
    }

    [Fact, Trait("Rule", "A2.5")]
    public async Task A2_5_Password_keeps_its_case()
    {
        var user = await server.CreateAccountAsync(password: "Mixed Case Phrase");

        (await server.TryLoginAsync(user.Username, "mixed case phrase")).Expect(HttpStatusCode.Unauthorized, "wrong case");
    }

    [Theory, Trait("Rule", "A2.6")]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   \t ")]
    [InlineData("101")]
    public async Task A2_6_Invalid_display_name_is_rejected_on_create_and_update(string? displayName)
    {
        if (displayName == "101") displayName = new string('d', 101);
        using var admin = await server.SignInAsRootAsync();
        var user = await AccountServer.CreateAccountAsync(admin);

        (await admin.PostAsync("/api/v1/users",
                new { username = AccountServer.NewName(), displayName, password = GoodPassword, isAdmin = false }))
            .ExpectFieldError("displayName", "create");
        (await admin.PutAsync($"/api/v1/users/{user.UserId}", new { displayName, isAdmin = false, isDisabled = false }))
            .ExpectFieldError("displayName", "update");

        (await AccountServer.FindUserAsync(admin, user.UserId)).GetProperty("displayName").GetString().Should().Be(user.DisplayName);
    }

    [Fact, Trait("Rule", "A2.6")]
    public async Task A2_6_Display_name_is_trimmed_before_its_length_is_checked()
    {
        using var admin = await server.SignInAsRootAsync();
        var longest = "\u00c9" + new string('d', 98) + "\u5bc6";

        var created = await admin.PostAsync("/api/v1/users",
            new { username = AccountServer.NewName(), displayName = $"   {longest}   ", password = GoodPassword, isAdmin = false });
        created.Expect(HttpStatusCode.Created, "100 characters after trimming");
        created.Json.GetProperty("displayName").GetString().Should().Be(longest);

        var updated = await admin.PutAsync($"/api/v1/users/{created.Json.GetProperty("userId").GetGuid()}",
            new { displayName = "  X  ", isAdmin = false, isDisabled = false });
        updated.Expect(HttpStatusCode.OK, "one character after trimming");
        updated.Json.GetProperty("displayName").GetString().Should().Be("X");
    }

    [Fact, Trait("Rule", "A2.6")]
    public async Task A2_6_Display_name_with_a_nul_character_is_no_server_error()
    {
        using var admin = await server.SignInAsRootAsync();

        var response = await admin.PostAsync("/api/v1/users",
            new { username = AccountServer.NewName(), displayName = "nul\0name", password = GoodPassword, isAdmin = false });

        response.Status.Should().BeOneOf([HttpStatusCode.Created, HttpStatusCode.UnprocessableEntity], "{0}", response);
    }

    [Fact, Trait("Rule", "A2.7")]
    public async Task A2_7_Passwords_are_not_in_the_database_in_any_simple_form()
    {
        var user = await server.CreateAccountAsync(password: "Zq7.kept.secret.Kx9.first");
        using var session = await server.SignInAsync(user);
        (await server.TryLoginAsync(user.Username, "Zq7.wrong.guess.Kx9")).Expect(HttpStatusCode.Unauthorized, "a wrong guess");
        (await session.PostAsync("/api/v1/auth/change-password",
                new { currentPassword = user.Password, newPassword = "Zq7.kept.secret.Kx9.second" }))
            .Expect(HttpStatusCode.NoContent, "change the password");
        await server.IssueTokenAsync(user with { Password = "Zq7.kept.secret.Kx9.second" });
        string[] passwords = [AccountServer.RootPassword, user.Password, "Zq7.kept.secret.Kx9.second", "Zq7.wrong.guess.Kx9"];

        (await SecretScan.FindAsync(server.App.ConnectionString, passwords)).Should().BeEmpty();
        (await SecretScan.FindBytesAsync(server.App.ConnectionString, passwords.SelectMany(SecretScan.PlainDigests).ToArray()))
            .Should().BeEmpty("a digest without salt is not enough");
    }

    [Fact, Trait("Rule", "A2.7")]
    public async Task A2_7_Equal_passwords_are_stored_with_different_salts()
    {
        using var admin = await server.SignInAsRootAsync();
        var first = await AccountServer.CreateAccountAsync(admin, password: GoodPassword);
        var second = await AccountServer.CreateAccountAsync(admin, password: GoodPassword);
        var rows = await SecretScan.DumpAsync(server.App.ConnectionString);

        var ofFirst = StoredValues(rows, first);
        var ofSecond = StoredValues(rows, second);

        ofFirst.Should().NotBeEmpty();
        ofFirst.Intersect(ofSecond).Should().BeEmpty("equal stored values would show that both users have the same password");
    }

    // Ids and times can be equal for harmless reasons, for example the administrator who created both.
    private static List<string> StoredValues(List<string> rows, Account account) => rows
        .Where(r => r.Contains(account.UserId.ToString(), StringComparison.OrdinalIgnoreCase) || r.Contains(account.Username, StringComparison.OrdinalIgnoreCase))
        .SelectMany(SecretScan.ValuesOf)
        .Where(v => v.Length >= 20 && !Guid.TryParse(v, out _) && !DateTimeOffset.TryParse(v, out _))
        .ToList();

    private static Dictionary<string, object?> User(string? username, string? password = GoodPassword) => new()
    {
        ["username"] = username, ["displayName"] = "Somebody", ["password"] = password, ["isAdmin"] = false,
    };
}
