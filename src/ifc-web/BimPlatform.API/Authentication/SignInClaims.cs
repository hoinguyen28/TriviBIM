using System.Security.Claims;
using BimPlatform.Domain.Entities;

namespace BimPlatform.API.Authentication;

public static class SignInClaims
{
    public const string SignInId = "sign_in_id";
    public const string AdministratorRole = "Administrator";

    public static ClaimsPrincipal PrincipalOf(SignIn signIn, string scheme)
    {
        var identity = new ClaimsIdentity(scheme);
        identity.AddClaim(new Claim(ClaimTypes.NameIdentifier, signIn.UserId.ToString()));
        identity.AddClaim(new Claim(ClaimTypes.Name, signIn.User.Username));
        identity.AddClaim(new Claim(SignInId, signIn.Id.ToString()));
        if (signIn.User.IsAdmin)
            identity.AddClaim(new Claim(ClaimTypes.Role, AdministratorRole));
        return new ClaimsPrincipal(identity);
    }

    public static bool IsWebSession(this ClaimsPrincipal user)
        => user.Identity?.AuthenticationType == AuthenticationSchemes.WebSession;
}
