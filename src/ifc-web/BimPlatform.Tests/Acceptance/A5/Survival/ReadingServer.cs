using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Acceptance.A4.RealServer;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>
/// One server that a test can kill, stop and start again. A kill needs the server in its own process; a normal stop
/// is only possible with the server in memory, because Windows has no signal for a program without a window.
/// </summary>
public sealed class ReadingServer : IAsyncLifetime
{
    private readonly RealServerFixture _process = new();
    private bool _isInMemory;
    private bool _isRunning;

    public TestApp App => _process.App;
    public string Output => _process.Output;
    internal ReadingGate Gate { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _process.InitializeAsync();
        _isRunning = true;
        Gate = await ReadingGate.CreateAsync(App, await NewModelAsync());
    }

    /// <summary>Every test starts with a running process and an open gate, also after a test that failed in the middle.</summary>
    public async Task ResetAsync()
    {
        await Gate.OpenAsync();
        if (_isInMemory) await StopAsync();
        if (!_isRunning) await StartAsync();
    }

    /// <summary>A model in a new project. Only while the server runs in its own process.</summary>
    public Task<ModelClient> NewModelAsync() => _process.NewModelAsync();

    /// <summary>The model for the present start of the server.</summary>
    public ModelClient Again(ModelClient model)
    {
        if (!_isInMemory) return model.With(_process.NewCaller());
        var client = App.CreateClient();
        client.DefaultRequestHeaders.TryAddWithoutValidation("Authorization", "Bearer " + _process.Token);
        return model.With(new ApiCaller(client));
    }

    /// <summary>Ends the process at once. The gate is open afterwards.</summary>
    public async Task KillAsync()
    {
        await _process.KillAsync();
        _isRunning = false;
        await Gate.LetDatabaseFinishAsync();
    }

    public async Task StartAsync(string? culture = null)
    {
        await _process.StartAsync(culture);
        _isRunning = true;
    }

    /// <summary>Starts the server in memory. This sends no request to it.</summary>
    public void StartInMemory()
    {
        App.Start();
        _isInMemory = _isRunning = true;
    }

    /// <summary>The normal stop of the server in memory.</summary>
    public async Task StopAsync()
    {
        await App.StopAsync();
        _isInMemory = _isRunning = false;
    }

    public Task DisposeAsync() => _process.DisposeAsync();
}
