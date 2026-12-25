using BimPlatform.Application.Accounts.Rules;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;

namespace BimPlatform.Application.Accounts.Services;

/// <summary>The only place that checks a password, so every endpoint counts failures and respects the lock alike.</summary>
public class CredentialVerifier(IUserAccountRepository users, IPasswordHasher hasher, TimeProvider clock)
{
    public async Task<UserAccount?> VerifyAsync(string username, string password, CancellationToken ct)
        => await VerifyAsync(AccountRules.IsUsername(username) ? await users.GetByUsernameAsync(username, ct) : null, password);

    /// <summary>Returns the account when the password is right and the account may sign in, otherwise null.</summary>
    public async Task<UserAccount?> VerifyAsync(UserAccount? user, string password)
    {
        var isRight = hasher.Verify(user?.PasswordHash, password);
        if (user is null) return null;
        if (isRight) return user.CanSignIn(clock.GetUtcNow()) ? user : null;

        // Not cancellable: a client that disconnects early must not get a guess that is not counted.
        await users.RecordFailedSignInAsync(user.Id, clock.GetUtcNow());
        return null;
    }
}
