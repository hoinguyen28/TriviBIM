using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Services;

namespace BimPlatform.Application.ModelVersions.Services;

/// <summary>Reads the stored file of a version and tells a bad file from a storage that is away.</summary>
public class VersionFileParser(IIfcParserService parser, IFileStorageService storage)
{
    private const int MaxTries = 5;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Throws <see cref="VersionParseException"/> when the file will never be readable, and the exception of the
    /// storage when that is away.
    /// </summary>
    public async Task<ParsedIfcData> ParseAsync(ModelVersion version, CancellationToken ct)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                await using var file = storage.OpenRead(version.StoragePath.Value);
                // The parser cannot be stopped in the middle, but a normal stop of the server must not wait for it.
                return await parser.ParseAsync(file, ct).WaitAsync(ct);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested && ex is IOException or UnauthorizedAccessException)
            {
                if (storage.IsAway()) throw;
                // The first look can fall into the moment at which the storage comes back.
                var isMissing = ex is FileNotFoundException or DirectoryNotFoundException;
                if (isMissing && attempt > 1) throw new VersionParseException(ParseFailures.Missing, ex);
                if (attempt == MaxTries) throw new VersionParseException(ParseFailures.NotOpened, ex);
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                throw new VersionParseException(ParseFailures.Unreadable, ex);
            }
            await Task.Delay(RetryDelay, ct);
        }
    }
}
