using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A4.RealServer;

/// <summary>The server in its own process, for what the in-memory test server does not have: connections and a sudden end.</summary>
public sealed class RealServerFixture : IAsyncLifetime
{
    private ServerProcess _process = null!;

    public TestApp App { get; private set; } = null!;
    public Uri Address => _process.Address;

    /// <summary>A token of the only account. It stays valid over a restart.</summary>
    public string Token { get; private set; } = "";

    public async Task InitializeAsync()
    {
        App = await TestApp.CreateAsync();
        await AccountServer.CreateAdminAsync(App, AccountServer.RootName, AccountServer.RootPassword);
        _process = await ServerProcess.StartAsync(App);
        using var anonymous = new ApiCaller(new HttpClient { BaseAddress = Address });
        Token = (await anonymous.PostAsync("/api/v1/auth/token",
                new { username = AccountServer.RootName, password = AccountServer.RootPassword, deviceName = "test" }))
            .Expect(HttpStatusCode.OK, "setup: get a token").Json.GetProperty("token").GetString()!;
    }

    /// <summary>A caller for the present process. After a restart a new one is needed.</summary>
    public ApiCaller NewCaller()
    {
        var client = new HttpClient { BaseAddress = Address };
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + Token);
        return new ApiCaller(client);
    }

    public async Task<ModelClient> NewModelAsync()
    {
        var caller = NewCaller();
        return await ModelClient.CreateAsync(caller, await caller.CreateProjectAsync());
    }

    public async Task KillAndStartAsync()
    {
        await _process.DisposeAsync();
        _process = await ServerProcess.StartAsync(App);
    }

    public async Task DisposeAsync()
    {
        if (_process is not null) await _process.DisposeAsync();
        await App.DisposeAsync();
    }
}
