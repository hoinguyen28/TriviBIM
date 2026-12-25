using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;

namespace BimPlatform.Application.Accounts.Services;

/// <summary>Finds the sign-in behind a request. Read from the database every time, so changes count at once.</summary>
public class SignInAuthenticator(ISignInRepository signIns, TimeProvider clock)
{
    public async Task<SignIn?> AuthenticateAsync(SignInKind kind, string secret, CancellationToken ct)
    {
        var now = clock.GetUtcNow();
        var signIn = await signIns.FindActiveAsync(kind, SignInSecret.HashOf(secret), now, ct);
        if (signIn?.ExtendedUntil(now) is { } end)
            await signIns.ExtendAsync(signIn.Id, end, now, ct);
        return signIn;
    }
}
