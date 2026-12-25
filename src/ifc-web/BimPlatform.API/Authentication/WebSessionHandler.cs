using System.Text.Encodings.Web;
using BimPlatform.Application.Accounts.Services;
using BimPlatform.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace BimPlatform.API.Authentication;

public class WebSessionHandler(
    SignInAuthenticator authenticator,
    IOptionsMonitor<AuthenticationSchemeOptions> options,
    ILoggerFactory logger,
    UrlEncoder encoder) : SignInAuthenticationHandler(SignInKind.Web, authenticator, options, logger, encoder)
{
    protected override string? ReadSecret() => SessionCookie.Read(Request);
}
