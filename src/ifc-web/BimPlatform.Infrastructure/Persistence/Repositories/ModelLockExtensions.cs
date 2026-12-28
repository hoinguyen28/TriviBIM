using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

internal static class ModelLockExtensions
{
    /// <summary>
    /// Puts uploads to a model and deletions in it in order until the transaction ends. Null when there is no such
    /// model, also when it was deleted while this call waited.
    /// </summary>
    public static Task<Model?> LockModelAsync(this BimPlatformDbContext db, Guid projectId, Guid modelId, CancellationToken ct)
        => db.Models
            .FromSql($"""SELECT * FROM "Models" WHERE "Id" = {modelId} AND "ProjectId" = {projectId} FOR UPDATE""")
            .FirstOrDefaultAsync(ct);
}
