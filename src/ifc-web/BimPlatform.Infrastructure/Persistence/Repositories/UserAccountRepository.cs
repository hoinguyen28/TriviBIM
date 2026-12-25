using System.Linq.Expressions;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

// Every change writes the account row first. That row lock puts sign-ins, resets and updates of one user in order.
public class UserAccountRepository(BimPlatformDbContext db) : IUserAccountRepository
{
    private const long AdministratorChangeLock = 0x5472_6976_6941_646D;

    public Task<UserAccount?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(u => u.Id == id, ct);

    public Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken ct = default)
    {
        var name = UserAccount.Normalize(username);
        return db.UserAccounts.AsNoTracking().FirstOrDefaultAsync(u => u.NormalizedUsername == name, ct);
    }

    public async Task<IReadOnlyList<UserAccount>> GetAllAsync(CancellationToken ct = default)
        => await db.UserAccounts.AsNoTracking().OrderBy(u => u.NormalizedUsername).ToListAsync(ct);

    public async Task<bool> TryAddAsync(UserAccount user, CancellationToken ct = default)
    {
        db.UserAccounts.Add(user);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            db.Entry(user).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<AccountUpdateResult> UpdateAsync(
        Guid id, string displayName, bool isAdmin, bool isDisabled, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Two administrators who remove each other change different rows, so row locks alone would let both through.
        await db.Database.ExecuteSqlAsync($"SELECT pg_advisory_xact_lock({AdministratorChangeLock})", ct);

        var user = await db.UserAccounts.FirstOrDefaultAsync(u => u.Id == id, ct);
        if (user is null)
            return AccountUpdateResult.NotFound;
        if ((!isAdmin || isDisabled) && !await db.UserAccounts.AnyAsync(u => u.Id != id && u.IsAdmin && !u.IsDisabled, ct))
            return AccountUpdateResult.LastAdministrator;

        user.Update(displayName, isAdmin, isDisabled);
        await db.SaveChangesAsync(ct);
        if (isDisabled)
            await EndSignInsAsync(s => s.UserId == id, ct);
        await transaction.CommitAsync(ct);
        return AccountUpdateResult.Updated;
    }

    public Task RecordFailedSignInAsync(Guid id, DateTimeOffset now)
    {
        var time = now.UtcDateTime;
        var lockEnd = time + UserAccount.LockDuration;
        const int last = UserAccount.FailuresBeforeLock - 1;
        return db.UserAccounts
            .Where(u => u.Id == id && (u.LockedUntil == null || u.LockedUntil <= time))
            .ExecuteUpdateAsync(set => set
                .SetProperty(u => u.LockedUntil, u => u.FailedSignIns >= last ? lockEnd : null)
                .SetProperty(u => u.FailedSignIns, u => u.FailedSignIns >= last ? 0 : u.FailedSignIns + 1));
    }

    public async Task<bool> TryChangePasswordAsync(
        UserAccount verified, string newHash, Guid keptSignInId, DateTimeOffset now, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var changed = await db.UserAccounts.StillVerified(verified, now)
            .ExecuteUpdateAsync(set => set
                .SetProperty(u => u.PasswordHash, newHash)
                .SetProperty(u => u.FailedSignIns, 0), ct);
        if (changed == 0)
            return false;
        await EndSignInsAsync(s => s.UserId == verified.Id && s.Id != keptSignInId, ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    public async Task<bool> TryResetPasswordAsync(Guid id, string newHash, CancellationToken ct = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var changed = await db.UserAccounts.Where(u => u.Id == id)
            .ExecuteUpdateAsync(set => set
                .SetProperty(u => u.PasswordHash, newHash)
                .SetProperty(u => u.FailedSignIns, 0)
                .SetProperty(u => u.LockedUntil, (DateTime?)null), ct);
        if (changed == 0)
            return false;
        await EndSignInsAsync(s => s.UserId == id, ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private Task<int> EndSignInsAsync(Expression<Func<SignIn, bool>> which, CancellationToken ct)
        => db.SignIns.Where(which).ExecuteDeleteAsync(ct);
}
