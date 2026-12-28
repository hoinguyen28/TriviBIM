namespace BimPlatform.Application.ModelVersions.Services;

/// <summary>
/// A file that is stored but belongs to no version yet. Disposing gives it up, unless a version uses it by then.
/// </summary>
public sealed class ReceivedFile(string storagePath, long sizeInBytes, string sha256, bool isCompleteIfc, Func<Task> giveUp)
    : IAsyncDisposable
{
    public string StoragePath => storagePath;
    public long SizeInBytes => sizeInBytes;
    public string Sha256 => sha256;
    public bool IsCompleteIfc => isCompleteIfc;

    public async ValueTask DisposeAsync() => await giveUp();
}
