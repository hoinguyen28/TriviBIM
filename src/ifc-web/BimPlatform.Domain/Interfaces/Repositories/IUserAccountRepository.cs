using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IUserAccountRepository
{
    Task<UserAccount?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<UserAccount?> GetByUsernameAsync(string username, CancellationToken ct = default);
    Task<IReadOnlyList<UserAccount>> GetAllAsync(CancellationToken ct = default);

    /// <summary>Returns false when the user name is taken.</summary>
    Task<bool> TryAddAsync(UserAccount user, CancellationToken ct = default);

    /// <summary>Keeps at least one enabled administrator. Disabling also ends all sign-ins of the user.</summary>
    Task<AccountUpdateResult> UpdateAsync(Guid id, string displayName, bool isAdmin, bool isDisabled, CancellationToken ct = default);

    /// <summary>Counts one failure and locks the account at the limit. Does nothing while the account is locked.</summary>
    Task RecordFailedSignInAsync(Guid id, DateTimeOffset now);

    /// <summary>
    /// Replaces a password the caller just verified and ends every sign-in except <paramref name="keptSignInId"/>.
    /// Returns false when the account was changed, disabled or locked since then.
    /// </summary>
    Task<bool> TryChangePasswordAsync(UserAccount verified, string newHash, Guid keptSignInId, DateTimeOffset now, CancellationToken ct = default);

    /// <summary>Sets the password, clears the lock and ends all sign-ins. Returns false for an unknown user.</summary>
    Task<bool> TryResetPasswordAsync(Guid id, string newHash, CancellationToken ct = default);
}
