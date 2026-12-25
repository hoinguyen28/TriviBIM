using BimPlatform.Domain.Entities;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

internal static class UserAccountQueries
{
    /// <summary>The account, but only if the password verified a moment ago is still current and it may still sign in.</summary>
    public static IQueryable<UserAccount> StillVerified(this IQueryable<UserAccount> users, UserAccount verified, DateTimeOffset now)
    {
        var time = now.UtcDateTime;
        return users.Where(u => u.Id == verified.Id && u.PasswordHash == verified.PasswordHash
            && !u.IsDisabled && (u.LockedUntil == null || u.LockedUntil <= time));
    }
}
