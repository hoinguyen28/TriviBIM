using System.Net;
using System.Net.Sockets;
using BimPlatform.Tests.Support;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class FirstAdministratorTests(AccountServer server) : IClassFixture<AccountServer>
{
    [Fact, Trait("Rule", "A2.1")]
    public async Task A2_1_Command_prepares_an_empty_database_and_does_not_start_the_web_server()
    {
        // The configured address is taken, so a command that starts the web server cannot succeed.
        using var occupied = new TcpListener(IPAddress.Loopback, 0);
        occupied.Start();
        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?>
        {
            ["urls"] = $"http://127.0.0.1:{((IPEndPoint)occupied.LocalEndpoint).Port}",
        });
        const string password = "first admin pass phrase";

        var result = await ServerCommand.RunAsync(app, password + "\n", "create-admin", "--username", "first");

        result.ExitCode.Should().Be(0, "output was: {0} {1}", result.Output, result.Error);
        (result.Output + result.Error).Should().NotContain(password).And.NotContain("Now listening on");
        (await new Database(app.ConnectionString).MigrationHistoryAsync()).Should().NotBeEmpty();

        app.Start();
        using var caller = new ApiCaller(app.CreateClient());
        var login = await caller.PostAsync("/api/v1/auth/login", new { username = "first", password });
        login.Expect(HttpStatusCode.OK, "sign in as the new administrator");
        login.Json.GetProperty("username").GetString().Should().Be("first");
        login.Json.GetProperty("isAdmin").GetBoolean().Should().BeTrue();
        login.Json.GetProperty("displayName").GetString()!.Trim().Length.Should().BeInRange(1, 100);
        (await caller.GetAsync("/api/v1/users")).Expect(HttpStatusCode.OK, "the first administrator can administer");
    }

    [Theory, Trait("Rule", "A2.1"), Trait("Rule", "A2.5")]
    [InlineData("  spaces around it  ", "\n")]
    [InlineData("windows line end", "\r\n")]
    [InlineData("no line end at all", "")]
    [InlineData("only the first line", "\nsecond line is ignored\n")]
    [InlineData("p\u00e4ssw\u00f6rd \u5bc6\u7801 \u043f\u0430\u0440\u043e\u043b\u044c", "\n")]
    public async Task A2_1_Password_is_exactly_the_first_input_line(string password, string ending)
    {
        var username = AccountServer.NewName("cmd");

        var result = await ServerCommand.RunAsync(server.App, password + ending, "create-admin", "--username", username);

        result.ExitCode.Should().Be(0, "output was: {0} {1}", result.Output, result.Error);
        (result.Output + result.Error).Should().NotContain(password);
        (await server.TryLoginAsync(username, password)).Expect(HttpStatusCode.OK, "the running server knows the new account");
        if (password != password.Trim())
            (await server.TryLoginAsync(username, password.Trim())).Expect(HttpStatusCode.Unauthorized, "the password was not trimmed");
    }

    [Theory, Trait("Rule", "A2.2")]
    [InlineData("ab", "good pass phrase")]
    [InlineData("has space", "good pass phrase")]
    [InlineData("\u00fcmlaut", "good pass phrase")]
    [InlineData("", "good pass phrase")]
    [InlineData("a234567890123456789012345678901234567890123456789012345678901234x", "good pass phrase")]
    [InlineData("valid.name.1", "nine char")]
    [InlineData("valid.name.1", "")]
    [InlineData("valid.name.1", "VALID.name.1")]
    public async Task A2_2_Invalid_name_or_password_fails_and_changes_nothing(string username, string password)
    {
        var before = await SecretScan.DumpAsync(server.App.ConnectionString);

        var result = await ServerCommand.RunAsync(server.App, password + "\n", "create-admin", "--username", username);

        result.ExitCode.Should().NotBe(0);
        if (password.Length > 0)
            (result.Output + result.Error).Should().NotContain(password);
        (await SecretScan.DumpAsync(server.App.ConnectionString)).Should().Equal(before);
    }

    [Fact, Trait("Rule", "A2.2"), Trait("Rule", "A2.5")]
    public async Task A2_2_Password_of_129_characters_fails()
    {
        var username = AccountServer.NewName("cmd");
        var password = new string('p', 129);

        var result = await ServerCommand.RunAsync(server.App, password + "\n", "create-admin", "--username", username);

        result.ExitCode.Should().NotBe(0);
        (result.Output + result.Error).Should().NotContain(password);
        (await server.TryLoginAsync(username, password)).Status.Should().NotBe(HttpStatusCode.OK);
    }

    [Fact, Trait("Rule", "A2.2"), Trait("Rule", "A2.4")]
    public async Task A2_2_Existing_name_in_another_case_fails_and_keeps_the_account()
    {
        var user = await server.CreateAccountAsync(username: AccountServer.NewName("taken"));
        var before = await SecretScan.DumpAsync(server.App.ConnectionString);
        const string password = "take over the account";

        var result = await ServerCommand.RunAsync(
            server.App, password + "\n", "create-admin", "--username", user.Username.ToUpperInvariant());

        result.ExitCode.Should().NotBe(0);
        (result.Output + result.Error).Should().NotContain(password);
        (await SecretScan.DumpAsync(server.App.ConnectionString)).Should().Equal(before);
        (await server.TryLoginAsync(user.Username, password)).Expect(HttpStatusCode.Unauthorized, "the password did not change");
        var login = await server.TryLoginAsync(user.Username, user.Password);
        login.Expect(HttpStatusCode.OK, "the old password still works");
        login.Json.GetProperty("isAdmin").GetBoolean().Should().BeFalse("the account must not become an administrator");
    }

    [Theory, Trait("Rule", "A2.2")]
    [InlineData("--password")]
    [InlineData("--Password")]
    [InlineData(null)]
    public async Task A2_2_Password_as_argument_is_not_accepted(string? option)
    {
        var username = AccountServer.NewName("arg");
        const string password = "argument pass phrase";
        string[] arguments = ["create-admin", "--username", username, .. option is null ? [password] : new[] { option, password }];

        var result = await ServerCommand.RunAsync(server.App, null, arguments);

        result.ExitCode.Should().NotBe(0);
        (result.Output + result.Error).Should().NotContain(password);
        (await server.TryLoginAsync(username, password)).Expect(HttpStatusCode.Unauthorized, "no account was created");
    }

    [Fact, Trait("Rule", "A2.2")]
    public async Task A2_2_Missing_user_name_fails()
    {
        var before = await SecretScan.DumpAsync(server.App.ConnectionString);

        var result = await ServerCommand.RunAsync(server.App, "good pass phrase\n", "create-admin");

        result.ExitCode.Should().NotBe(0);
        (result.Output + result.Error).Should().NotContain("good pass phrase");
        (await SecretScan.DumpAsync(server.App.ConnectionString)).Should().Equal(before);
    }

    [Fact, Trait("Rule", "A2.2"), Trait("Rule", "A2.4")]
    public async Task A2_2_Two_commands_at_once_create_one_account()
    {
        var username = AccountServer.NewName("twice");

        var results = await Task.WhenAll(
            ServerCommand.RunAsync(server.App, "pass phrase one\n", "create-admin", "--username", username),
            ServerCommand.RunAsync(server.App, "pass phrase two\n", "create-admin", "--username", username.ToUpperInvariant()));

        results.Count(r => r.ExitCode == 0).Should().Be(1);
        var logins = new[]
        {
            await server.TryLoginAsync(username, "pass phrase one"),
            await server.TryLoginAsync(username, "pass phrase two"),
        };
        logins.Count(l => l.Status == HttpStatusCode.OK).Should().Be(1);
    }

    [Fact, Trait("Rule", "A2.3")]
    public async Task A2_3_Server_starts_without_any_account_or_password()
    {
        await using var app = await TestApp.StartAsync();
        using var caller = new ApiCaller(app.CreateClient());

        (await caller.GetAsync("/health")).Expect(HttpStatusCode.OK, "the server runs");
        (await caller.MeAsync()).Expect(HttpStatusCode.Unauthorized, "nobody is signed in");
        foreach (var (username, password) in new[] { ("admin", "admin"), ("admin", "password"), ("administrator", "administrator") })
        {
            var login = await caller.PostAsync("/api/v1/auth/login", new { username, password });
            login.Expect(HttpStatusCode.Unauthorized, "there is no default account");
        }
    }
}
