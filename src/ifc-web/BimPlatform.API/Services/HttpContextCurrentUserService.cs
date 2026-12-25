using System.Security.Claims;
using BimPlatform.API.Authentication;
using BimPlatform.Application.Common.Interfaces;

namespace BimPlatform.API.Services;

public class HttpContextCurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HttpContextCurrentUserService(IHttpContextAccessor httpContextAccessor)
        => _httpContextAccessor = httpContextAccessor;

    private ClaimsPrincipal? User => _httpContextAccessor.HttpContext?.User;

    public string UserId => User?.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
    public bool IsAuthenticated => User?.Identity?.IsAuthenticated ?? false;
    public Guid AccountId => Guid.Parse(UserId);
    public Guid SignInId => Guid.Parse(User!.FindFirstValue(SignInClaims.SignInId)!);
}
