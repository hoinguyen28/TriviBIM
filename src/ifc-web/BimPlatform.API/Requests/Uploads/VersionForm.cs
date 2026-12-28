using BimPlatform.Application.ModelVersions.Services;

namespace BimPlatform.API.Requests.Uploads;

/// <summary>What the upload form held. Disposing gives the file up, unless a version uses it by then.</summary>
public sealed class VersionForm : IDisposable
{
    public string? FileName { get; set; }
    public ReceivedFile? File { get; set; }
    public string? Note { get; set; }

    public void Dispose() => File?.Dispose();
}
