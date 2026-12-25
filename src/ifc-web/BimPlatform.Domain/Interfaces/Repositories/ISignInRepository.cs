using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface ISignInRepository
{
    /// <summary>
    /// Stores the sign-in and resets the failure count. Returns false when the account was changed, disabled or locked
    /// after its password was verified, so a sign-in in progress cannot survive a password reset.
    /// </summary>
    Task<bool> TryAddAsync(SignIn signIn, UserAccount verified, DateTimeOffset now, CancellationToken ct = default);

    Task<SignIn?> FindActiveAsync(SignInKind kind, byte[] secretHash, DateTimeOffset now, CancellationToken ct = default);
    Task ExtendAsync(Guid id, DateTime expiresAt, DateTimeOffset now, CancellationToken ct = default);
    Task<IReadOnlyList<SignIn>> GetActiveAsync(Guid userId, SignInKind kind, DateTimeOffset now, CancellationToken ct = default);
    Task RemoveAsync(Guid id, CancellationToken ct = default);

    /// <summary>Removes an active token of this user. Returns false when there is none with this id.</summary>
    Task<bool> TryRemoveTokenAsync(Guid id, Guid userId, DateTimeOffset now, CancellationToken ct = default);
}
