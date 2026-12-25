using Microsoft.AspNetCore.Authentication;

namespace BimPlatform.API.Authentication;

public static class AuthenticationSetup
{
    public static IServiceCollection AddSignIn(this IServiceCollection services)
    {
        services.AddAuthentication(AuthenticationSchemes.ByRequest)
            // A bearer header decides alone: a bad token must not fall back to the session cookie.
            .AddPolicyScheme(AuthenticationSchemes.ByRequest, null, scheme => scheme.ForwardDefaultSelector = context =>
                BearerHeader.Read(context.Request) is null ? AuthenticationSchemes.WebSession : AuthenticationSchemes.AccessToken)
            .AddScheme<AuthenticationSchemeOptions, WebSessionHandler>(AuthenticationSchemes.WebSession, null)
            .AddScheme<AuthenticationSchemeOptions, AccessTokenHandler>(AuthenticationSchemes.AccessToken, null);

        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.WebSession, policy => policy
                .RequireAssertion(context => context.User.IsWebSession()))
            .AddPolicy(AuthorizationPolicies.Administrator, policy => policy
                .RequireAssertion(context => context.User.IsWebSession())
                .RequireRole(SignInClaims.AdministratorRole));
        return services;
    }

    private static bool IsWebSession(this System.Security.Claims.ClaimsPrincipal user)
        => user.Identity?.AuthenticationType == AuthenticationSchemes.WebSession;
}
