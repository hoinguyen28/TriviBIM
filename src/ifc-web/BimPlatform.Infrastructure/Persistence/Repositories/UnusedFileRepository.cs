using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class UnusedFileRepository(BimPlatformDbContext db) : IUnusedFileRepository
{
    public async Task ReserveAsync(string storagePath, CancellationToken ct = default)
    {
        db.UnusedFiles.Add(new UnusedFile(storagePath, isReserved: true));
        await db.SaveChangesAsync(ct);
    }

    public Task ReleaseAsync(string storagePath) => ReleaseAsync(db.UnusedFiles.Where(f => f.StoragePath == storagePath), CancellationToken.None);

    public Task ReleaseAllAsync(CancellationToken ct = default) => ReleaseAsync(db.UnusedFiles, ct);

    public async Task<IReadOnlyList<string>> GetReleasedAsync(CancellationToken ct = default)
        => await db.UnusedFiles.Where(f => !f.IsReserved).Select(f => f.StoragePath).ToListAsync(ct);

    public Task RemoveAsync(string storagePath, CancellationToken ct = default)
        => db.UnusedFiles.Where(f => f.StoragePath == storagePath).ExecuteDeleteAsync(ct);

    private static Task ReleaseAsync(IQueryable<UnusedFile> files, CancellationToken ct)
        => files.Where(f => f.IsReserved).ExecuteUpdateAsync(set => set.SetProperty(f => f.IsReserved, false), ct);
}
