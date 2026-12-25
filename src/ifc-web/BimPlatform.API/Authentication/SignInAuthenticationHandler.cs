using System.Text.Encodings.Web;
using BimPlatform.Application.Accounts.Services;
using BimPlatform.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace BimPlatform.API.Authentication;

public abstract class SignInAuthenticationHandler(
    SignInKind kind,
    SignInAuthenticator authenticator,
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    protected abstract string? ReadSecret();

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!NeedsSignIn(Context.GetEndpoint()) || ReadSecret() is not { } secret)
            return AuthenticateResult.NoResult();
        var signIn = await authenticator.AuthenticateAsync(kind, secret, Context.RequestAborted);
        return signIn is null
            ? AuthenticateResult.Fail("The sign-in is unknown or has ended.")
            : AuthenticateResult.Success(new AuthenticationTicket(SignInClaims.PrincipalOf(signIn, Scheme.Name), Scheme.Name));
    }

    // Public endpoints ignore the secret. /health must also answer while the database, and so this lookup, is down.
    private static bool NeedsSignIn(Endpoint? endpoint)
        => endpoint?.Metadata.GetMetadata<IAuthorizeData>() is not null
            && endpoint.Metadata.GetMetadata<IAllowAnonymous>() is null;
}
