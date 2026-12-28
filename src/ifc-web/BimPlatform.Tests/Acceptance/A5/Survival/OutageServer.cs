using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>A server of its own for tests during which nothing else could work with it.</summary>
public sealed class OutageServer : IAsyncLifetime
{
    public ProjectServer Projects { get; } = new();
    internal ReadingGate Gate { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Projects.InitializeAsync();
        Gate = await ReadingGate.CreateAsync(Projects.App, await Projects.NewModelAsync());
    }

    public Task DisposeAsync() => Projects.DisposeAsync();
}
