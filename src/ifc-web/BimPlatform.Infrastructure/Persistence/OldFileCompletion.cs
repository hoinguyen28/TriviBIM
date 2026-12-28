using System.Security.Cryptography;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Interfaces.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Infrastructure.Persistence;

/// <summary>
/// Adds what the migration of files from before models and versions could not do in SQL: the hash of their content,
/// and the key of the model name, for which the database has other upper-case rules than .NET.
/// </summary>
public class OldFileCompletion(BimPlatformDbContext db, IFileStorageService storage, ILogger<OldFileCompletion> logger)
{
    public async Task RunAsync(CancellationToken ct = default)
    {
        var versions = await db.ModelVersions.AsNoTracking().Where(v => v.Sha256 == "")
            .Select(v => new { v.Id, v.ModelId, ModelName = v.Model.Name, v.StoragePath }).ToListAsync(ct);
        foreach (var version in versions)
        {
            var key = Model.Normalize(version.ModelName);
            await db.Models.Where(m => m.Id == version.ModelId).ExecuteUpdateAsync(set => set.SetProperty(m => m.NormalizedName, key), ct);
            if (await HashAsync(version.StoragePath.Value, ct) is { } sha256)
                await db.ModelVersions.Where(v => v.Id == version.Id).ExecuteUpdateAsync(set => set.SetProperty(v => v.Sha256, sha256), ct);
        }
    }

    private async Task<string?> HashAsync(string storagePath, CancellationToken ct)
    {
        try
        {
            await using var file = storage.OpenRead(storagePath);
            return Convert.ToHexStringLower(await SHA256.HashDataAsync(file, ct));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // One lost file must not keep the server from starting.
            logger.LogWarning(ex, "The old file {Path} cannot be read; its hash is tried again at the next start.", storagePath);
            return null;
        }
    }
}
