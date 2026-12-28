using System.Buffers;
using System.Security.Cryptography;
using BimPlatform.Application.Common.Exceptions;
using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;

namespace BimPlatform.Application.ModelVersions.Services;

/// <summary>Stores an uploaded file and learns everything about it in one pass.</summary>
public class FileReceiver(
    IFileStorageService storage, IUnusedFileRepository unusedFiles, IUnusedFileCleanup cleanup, UploadLimit limit)
{
    private const int BufferSize = 128 * 1024;

    public async Task<ReceivedFile> ReceiveAsync(Stream source, CancellationToken ct)
    {
        var path = storage.NewPath();
        await unusedFiles.ReserveAsync(path, ct);
        try
        {
            var (size, sha256, isCompleteIfc) = await StoreAsync(source, path, ct);
            return new ReceivedFile(path, size, sha256, isCompleteIfc, () => GiveUpAsync(path));
        }
        catch
        {
            await GiveUpAsync(path);
            throw;
        }
    }

    private async Task GiveUpAsync(string path)
    {
        await unusedFiles.ReleaseAsync(path);
        cleanup.Request();
    }

    private async Task<(long Size, string Sha256, bool IsCompleteIfc)> StoreAsync(Stream source, string path, CancellationToken ct)
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var check = new IfcContentCheck();
        var size = 0L;
        var buffer = ArrayPool<byte>.Shared.Rent(BufferSize);
        try
        {
            await using var file = storage.Create(path);
            while (await ReadAsync(source, buffer, ct) is var count and > 0)
            {
                size += count;
                if (size > limit.MaxFileBytes)
                    throw new FileTooLargeException(limit.MaxFileBytes);

                hash.AppendData(buffer, 0, count);
                check.Add(buffer.AsSpan(0, count));
                await file.WriteAsync(buffer.AsMemory(0, count), ct);
            }
            // The database is about to say that this file exists, so it must survive a power failure too.
            file.Flush(flushToDisk: true);
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
        return (size, Convert.ToHexStringLower(hash.GetHashAndReset()), check.IsCompleteIfc);
    }

    // Only reading: a full disk is the server's fault and not the sender's.
    private static async Task<int> ReadAsync(Stream source, byte[] buffer, CancellationToken ct)
    {
        try
        {
            return await source.ReadAsync(buffer.AsMemory(0, BufferSize), ct);
        }
        catch (IOException ex)
        {
            throw new IncompleteUploadException(ex);
        }
    }
}
