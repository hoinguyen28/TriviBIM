using BimPlatform.API.Authentication;
using BimPlatform.Application.Accounts.Commands.ChangePassword;
using BimPlatform.Application.Accounts.Commands.CreateAccessToken;
using BimPlatform.Application.Accounts.Commands.RevokeAccessToken;
using BimPlatform.Application.Accounts.Commands.SignInWeb;
using BimPlatform.Application.Accounts.Commands.SignOut;
using BimPlatform.Application.Accounts.Queries.GetAccessTokens;
using BimPlatform.Application.Accounts.Queries.GetProfile;
using BimPlatform.Application.DTOs;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/auth")]
[Authorize]
[RequestSizeLimit(16 * 1024)]
public class AuthController(IMediator mediator) : ControllerBase
{
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromBody] SignInWebCommand command, CancellationToken ct)
    {
        var issued = await mediator.Send(command, ct);
        SessionCookie.Write(Response, issued.Secret);
        return Ok(UserProfileDto.From(issued.User));
    }

    [HttpPost("token")]
    [AllowAnonymous]
    public async Task<IActionResult> CreateToken([FromBody] CreateAccessTokenCommand command, CancellationToken ct)
        => Ok(await mediator.Send(command, ct));

    [HttpGet("me")]
    public async Task<IActionResult> GetProfile(CancellationToken ct)
        => Ok(await mediator.Send(new GetProfileQuery(), ct));

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(CancellationToken ct)
    {
        await mediator.Send(new SignOutCommand(), ct);
        if (User.Identity?.AuthenticationType == AuthenticationSchemes.WebSession)
            SessionCookie.Remove(Response);
        return NoContent();
    }

    [HttpGet("tokens")]
    public async Task<IActionResult> GetTokens(CancellationToken ct)
        => Ok(await mediator.Send(new GetAccessTokensQuery(), ct));

    [HttpDelete("tokens/{tokenId:guid}")]
    public async Task<IActionResult> RevokeToken(Guid tokenId, CancellationToken ct)
    {
        await mediator.Send(new RevokeAccessTokenCommand(tokenId), ct);
        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize(AuthorizationPolicies.WebSession)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordCommand command, CancellationToken ct)
    {
        await mediator.Send(command, ct);
        return NoContent();
    }
}
