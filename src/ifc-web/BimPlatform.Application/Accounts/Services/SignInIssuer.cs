using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;

namespace BimPlatform.Application.Accounts.Services;

public class SignInIssuer(CredentialVerifier credentials, ISignInRepository signIns, TimeProvider clock)
{
    public delegate SignIn Factory(Guid userId, byte[] secretHash, DateTimeOffset now);

    public async Task<IssuedSignIn> IssueAsync(string username, string password, Factory create, CancellationToken ct)
    {
        var user = await credentials.VerifyAsync(username, password, ct) ?? throw new SignInFailedException();
        var secret = SignInSecret.Create();
        var now = clock.GetUtcNow();
        var signIn = create(user.Id, SignInSecret.HashOf(secret), now);
        if (!await signIns.TryAddAsync(signIn, user, now, ct))
            throw new SignInFailedException();
        return new IssuedSignIn(secret, signIn, user);
    }
}
