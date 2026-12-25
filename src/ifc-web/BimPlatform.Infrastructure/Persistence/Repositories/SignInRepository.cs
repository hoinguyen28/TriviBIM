using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class SignInRepository(BimPlatformDbContext db) : ISignInRepository
{
    public async Task<bool> TryAddAsync(SignIn signIn, UserAccount verified, DateTimeOffset now, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var reset = await db.UserAccounts.StillVerified(verified, now)
            .ExecuteUpdateAsync(set => set.SetProperty(u => u.FailedSignIns, 0), ct);
        if (reset == 0)
            return false;

        await db.SignIns.Where(s => s.UserId == verified.Id && s.ExpiresAt <= now.UtcDateTime).ExecuteDeleteAsync(ct);
        db.SignIns.Add(signIn);
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public Task<SignIn?> FindActiveAsync(SignInKind kind, byte[] secretHash, DateTimeOffset now, CancellationToken ct = default)
        => Active(now).Include(s => s.User).AsNoTracking()
            .FirstOrDefaultAsync(s => s.SecretHash == secretHash && s.Kind == kind && !s.User.IsDisabled, ct);

    public Task ExtendAsync(Guid id, DateTime expiresAt, DateTimeOffset now, CancellationToken ct = default)
        => Active(now).Where(s => s.Id == id && s.ExpiresAt < expiresAt)
            .ExecuteUpdateAsync(set => set.SetProperty(s => s.ExpiresAt, expiresAt), ct);

    public async Task<IReadOnlyList<SignIn>> GetActiveAsync(Guid userId, SignInKind kind, DateTimeOffset now, CancellationToken ct = default)
        => await Active(now).AsNoTracking().Where(s => s.UserId == userId && s.Kind == kind)
            .OrderBy(s => s.CreatedAt).ToListAsync(ct);

    public Task RemoveAsync(Guid id, CancellationToken ct = default)
        => db.SignIns.Where(s => s.Id == id).ExecuteDeleteAsync(ct);

    public async Task<bool> TryRemoveTokenAsync(Guid id, Guid userId, DateTimeOffset now, CancellationToken ct = default)
        => await Active(now).Where(s => s.Id == id && s.UserId == userId && s.Kind == SignInKind.AddIn).ExecuteDeleteAsync(ct) > 0;

    private IQueryable<SignIn> Active(DateTimeOffset now) => db.SignIns.Where(s => s.ExpiresAt > now.UtcDateTime);
}
