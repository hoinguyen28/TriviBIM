using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A4.RealServer;

/// <summary>The server in its own process, for what the in-memory test server does not have: connections and a sudden end.</summary>
public sealed class RealServerFixture : IAsyncLifetime
{
    private ServerProcess? _process;
    private string _cookie = "";

    public TestApp App { get; private set; } = null!;
    public Uri Address => Process.Address;

    /// <summary>What the present process has written to its console, which is where the log goes.</summary>
    public string Output => Process.Output;

    private ServerProcess Process => _process ?? throw new InvalidOperationException("The server is not running.");

    /// <summary>A token of the only account. It stays valid over a restart.</summary>
    public string Token { get; private set; } = "";

    public async Task InitializeAsync()
    {
        App = await TestApp.CreateAsync();
        await AccountServer.CreateAdminAsync(App, AccountServer.RootName, AccountServer.RootPassword);
        _process = await ServerProcess.StartAsync(App);
        using var anonymous = NewCaller(null, null);
        _cookie = (await anonymous.PostAsync("/api/v1/auth/login", new { username = AccountServer.RootName, password = AccountServer.RootPassword }))
            .Expect(HttpStatusCode.OK, "setup: sign in").CookiePairs;
        Token = (await anonymous.PostAsync("/api/v1/auth/token",
                new { username = AccountServer.RootName, password = AccountServer.RootPassword, deviceName = "test" }))
            .Expect(HttpStatusCode.OK, "setup: get a token").Json.GetProperty("token").GetString()!;
    }

    /// <summary>A caller for the present process. After a restart a new one is needed.</summary>
    public ApiCaller NewCaller() => NewCaller("Authorization", "Bearer " + Token);

    /// <summary>Only a web session can create the project. Its creator is a member, so the token can do the rest.</summary>
    public async Task<ModelClient> NewModelAsync()
    {
        using var session = NewCaller("Cookie", _cookie);
        return await ModelClient.CreateAsync(NewCaller(), await session.CreateProjectAsync());
    }

    // The cookie is only for HTTPS, so a cookie jar would not send it to this address.
    private ApiCaller NewCaller(string? header, string? value)
    {
        var client = new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = Address };
        if (header is not null) client.DefaultRequestHeaders.TryAddWithoutValidation(header, value);
        return new ApiCaller(client);
    }

    public async Task KillAndStartAsync()
    {
        await KillAsync();
        await StartAsync();
    }

    public async Task KillAsync()
    {
        if (_process is not null) await _process.DisposeAsync();
        _process = null;
    }

    /// <param name="culture">The language of the server, for example "sv-SE"; without it that of the machine.</param>
    public async Task StartAsync(string? culture = null) => _process = await ServerProcess.StartAsync(App, culture);

    public async Task DisposeAsync()
    {
        await KillAsync();
        await App.DisposeAsync();
    }
}
