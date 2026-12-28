using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

internal static class ReleaseFilesExtensions
{
    // A large model has millions of property rows.
    private static readonly TimeSpan DeletionTimeout = TimeSpan.FromMinutes(10);

    public static void AllowLongDeletion(this BimPlatformDbContext db) => db.Database.SetCommandTimeout(DeletionTimeout);

    /// <summary>
    /// Writes the files of versions down for deletion. Call it in the transaction that deletes them, after locking
    /// their models, so that no upload can add a version in between.
    /// </summary>
    public static async Task ReleaseFilesAsync(this BimPlatformDbContext db, IQueryable<ModelVersion> versions, CancellationToken ct)
    {
        var paths = await versions.Select(v => v.StoragePath).ToListAsync(ct);
        db.UnusedFiles.AddRange(paths.Select(path => new UnusedFile(path.Value, isReserved: false)));
        await db.SaveChangesAsync(ct);
    }
}
