using BimPlatform.Application.ModelVersions.Services;

namespace BimPlatform.API.Requests.Uploads;

/// <summary>What the upload form held. Disposing gives the file up, unless a version uses it by then.</summary>
public sealed class VersionForm : IAsyncDisposable
{
    public string? FileName { get; set; }
    public ReceivedFile? File { get; set; }
    public string? Note { get; set; }

    public ValueTask DisposeAsync() => File?.DisposeAsync() ?? ValueTask.CompletedTask;
}
