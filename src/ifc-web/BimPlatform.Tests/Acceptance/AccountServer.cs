using System.Net;
using System.Text.Json;
using BimPlatform.Tests.Support;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance;

public sealed record Account(Guid UserId, string Username, string Password, string DisplayName, bool IsAdmin);

public sealed record IssuedToken(string Token, Guid TokenId, DateTimeOffset ExpiresAt);

/// <summary>A running server whose only account is <see cref="Root"/>, made with the create-admin command.</summary>
public class AccountServer : IAsyncLifetime
{
    public const string RootName = "Root.Admin";
    public const string RootPassword = "root admin pass phrase 1";

    public TestApp App { get; private set; } = null!;
    public Account Root { get; private set; } = null!;

    protected virtual Dictionary<string, string?> Settings => [];

    public async Task InitializeAsync()
    {
        App = await TestApp.CreateAsync(Settings);
        try
        {
            await CreateAdminAsync(App, RootName, RootPassword);
            App.Start();
            var login = await Anonymous().PostAsync("/api/v1/auth/login", new { username = RootName, password = RootPassword });
            login.Expect(HttpStatusCode.OK, "setup: sign in as the first administrator");
            Root = new Account(login.Json.GetProperty("userId").GetGuid(), RootName, RootPassword,
                login.Json.GetProperty("displayName").GetString()!, true);
        }
        catch
        {
            await App.DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync() => await App.DisposeAsync();

    public static async Task CreateAdminAsync(TestApp app, string username, string password)
    {
        CommandResult result;
        try
        {
            result = await ServerCommand.RunAsync(app, password + "\n", "create-admin", "--username", username);
        }
        catch (TimeoutException)
        {
            throw new XunitException("Setup: the create-admin command (rule A2.1) did not end. Is it implemented?");
        }
        if (result.ExitCode != 0)
            throw new XunitException($"Setup: create-admin (rule A2.1) ended with code {result.ExitCode}.\n{result.Output}\n{result.Error}");
    }

    public static string NewName(string prefix = "user") => $"{prefix}.{Guid.NewGuid().ToString("N")[..12]}";

    public ApiCaller Anonymous() => new(App.CreateClient());

    /// <summary>A caller that replays a copied cookie, with nothing in its cookie jar.</summary>
    public ApiCaller WithCookie(string cookie)
    {
        var client = App.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", cookie);
        return new ApiCaller(client) { Cookie = cookie };
    }

    /// <summary>A caller like the add-in: a bearer token and no X-CSRF header. Optionally also a cookie.</summary>
    public ApiCaller WithToken(string token, string? cookie = null)
    {
        var caller = cookie is null ? Anonymous() : WithCookie(cookie);
        caller.Client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + token);
        caller.Csrf = null;
        return caller;
    }

    public Task<ApiCaller> SignInAsRootAsync() => SignInAsync(Root);

    public Task<ApiCaller> SignInAsync(Account account) => SignInAsync(account.Username, account.Password);

    public async Task<ApiCaller> SignInAsync(string username, string password)
    {
        var caller = Anonymous();
        var response = await caller.PostAsync("/api/v1/auth/login", new { username, password });
        response.Expect(HttpStatusCode.OK, "setup: sign in");
        caller.Cookie = response.CookiePairs;
        if (caller.Cookie.Length == 0)
            throw new XunitException("Setup: login (rule A2.8) set no cookie.");
        return caller;
    }

    public Task<ApiResponse> TryLoginAsync(string username, string password) =>
        Anonymous().PostAsync("/api/v1/auth/login", new { username, password });

    public Task<ApiResponse> TryTokenAsync(string username, string password, string deviceName = "test device") =>
        Anonymous().PostAsync("/api/v1/auth/token", new { username, password, deviceName });

    public async Task<IssuedToken> IssueTokenAsync(Account account, string deviceName = "test device")
    {
        var response = await TryTokenAsync(account.Username, account.Password, deviceName);
        response.Expect(HttpStatusCode.OK, "setup: get a bearer token");
        return new IssuedToken(
            response.Json.GetProperty("token").GetString()!,
            response.Json.GetProperty("tokenId").GetGuid(),
            response.Json.GetProperty("expiresAt").GetDateTimeOffset());
    }

    public async Task<Account> CreateAccountAsync(bool isAdmin = false, string? username = null, string? password = null)
    {
        using var root = await SignInAsRootAsync();
        return await CreateAccountAsync(root, isAdmin, username, password);
    }

    public static async Task<Account> CreateAccountAsync(
        ApiCaller admin, bool isAdmin = false, string? username = null, string? password = null)
    {
        username ??= NewName();
        password ??= "pass phrase " + Guid.NewGuid().ToString("N");
        var displayName = "Display " + username;
        var response = await admin.PostAsync("/api/v1/users", new { username, displayName, password, isAdmin });
        response.Expect(HttpStatusCode.Created, "setup: create an account");
        return new Account(response.Json.GetProperty("userId").GetGuid(), username, password, displayName, isAdmin);
    }

    public static async Task<List<JsonElement>> ListUsersAsync(ApiCaller admin)
    {
        var response = await admin.GetAsync("/api/v1/users");
        response.Expect(HttpStatusCode.OK, "list the accounts");
        return response.Json.EnumerateArray().ToList();
    }

    public static async Task<JsonElement> FindUserAsync(ApiCaller admin, Guid userId) =>
        (await ListUsersAsync(admin)).Single(u => u.GetProperty("userId").GetGuid() == userId);

    public static Task<ApiResponse> UpdateAsync(ApiCaller admin, Account account, bool isAdmin, bool isDisabled) =>
        admin.PutAsync($"/api/v1/users/{account.UserId}", new { displayName = account.DisplayName, isAdmin, isDisabled });

    public async Task FailLoginsAsync(string username, int count)
    {
        for (var i = 0; i < count; i++)
            (await TryLoginAsync(username, "certainly wrong " + i)).Expect(HttpStatusCode.Unauthorized, "setup: a failed sign-in");
    }
}
