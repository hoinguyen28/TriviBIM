using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Starts every test from the same state of the shared server.</summary>
public abstract class SurvivalTest(ReadingServer server) : IAsyncLifetime
{
    protected ReadingServer Server => server;

    private protected ReadingGate Gate => server.Gate;

    public Task InitializeAsync() => server.ResetAsync();

    public Task DisposeAsync() => Gate.OpenAsync();

    /// <summary>Everything that was uploaded before is done when a version that is uploaded now is read (rule 1).</summary>
    protected async Task ReadAnotherVersionAsync(ModelClient model)
    {
        var another = Server.Again(model);
        (await another.WaitForEndAsync(await another.UploadIdAsync(UploadBody.Small))).GetProperty("status").GetString().Should().Be("Parsed");
    }

    /// <summary>Uploads a file at which the server stops, and waits until it does. The gate is closed afterwards.</summary>
    private protected async Task<Guid> UploadAndStopAsync(ModelClient model, UploadBody body)
    {
        await Gate.CloseAsync();
        var versionId = await model.UploadIdAsync(body);
        await Gate.WaitUntilStoppedAsync();
        return versionId;
    }
}
