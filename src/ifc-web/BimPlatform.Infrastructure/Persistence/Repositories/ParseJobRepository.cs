using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

/// <summary>Locks the version before its job, as a deletion does, so the two cannot block each other.</summary>
public class ParseJobRepository(BimPlatformDbContext db) : IParseJobRepository
{
    public async Task<ParseJob?> TakeNextAsync(Guid runId, CancellationToken ct = default)
    {
        while (await db.ParseJobs.OrderBy(j => j.Position).FirstOrDefaultAsync(ct) is { } job)
        {
            await using var transaction = await db.Database.BeginTransactionAsync(ct);
            if (await TrySetStatusAsync(job.VersionId, ModelVersionStatus.Parsing, null, ct))
            {
                job.BeginIn(runId);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                return job;
            }
            db.ChangeTracker.Clear();
        }
        return null;
    }

    public Task CompleteAsync(Guid versionId, CancellationToken ct = default)
        => EndAsync(versionId, ModelVersionStatus.Parsed, null, ct);

    public Task FailAsync(Guid versionId, string message, CancellationToken ct = default)
        => EndAsync(versionId, ModelVersionStatus.Failed, message, ct);

    public Task ReleaseAsync(Guid runId, CancellationToken ct = default)
        => db.ParseJobs.Where(j => j.RunId == runId).ExecuteUpdateAsync(set => set
            .SetProperty(j => j.Runs, j => j.Runs - 1)
            .SetProperty(j => j.RunId, (Guid?)null), ct);

    private async Task EndAsync(Guid versionId, ModelVersionStatus status, string? message, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        if (!await TrySetStatusAsync(versionId, status, message, ct)) return;
        await db.ParseJobs.Where(j => j.VersionId == versionId).ExecuteDeleteAsync(ct);
        await transaction.CommitAsync(ct);
    }

    private async Task<bool> TrySetStatusAsync(Guid versionId, ModelVersionStatus status, string? message, CancellationToken ct)
        => await db.ModelVersions.Where(v => v.Id == versionId).ExecuteUpdateAsync(set => set
            .SetProperty(v => v.Status, status)
            .SetProperty(v => v.ParseErrorMessage, message)
            .SetProperty(v => v.UpdatedAt, DateTime.UtcNow), ct) > 0;
}
