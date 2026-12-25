using System.Security.Claims;
using BimPlatform.API.Authentication;
using BimPlatform.Application.Common.Interfaces;

namespace BimPlatform.API.Services;

public class HttpContextCurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal User => httpContextAccessor.HttpContext!.User;

    public Guid AccountId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    public Guid SignInId => Guid.Parse(User.FindFirstValue(SignInClaims.SignInId)!);
    public bool IsAdministrator => User.IsWebSession() && User.IsInRole(SignInClaims.AdministratorRole);
}
