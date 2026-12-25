using BimPlatform.API.Authentication;
using BimPlatform.API.Requests;
using BimPlatform.Application.Accounts.Commands.CreateUser;
using BimPlatform.Application.Accounts.Commands.ResetPassword;
using BimPlatform.Application.Accounts.Commands.UpdateUser;
using BimPlatform.Application.Accounts.Queries.GetUsers;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/users")]
[Authorize(AuthorizationPolicies.Administrator)]
public class UsersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await mediator.Send(new GetUsersQuery(), ct));

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateUserCommand command, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created, await mediator.Send(command, ct));

    [HttpPut("{userId:guid}")]
    public async Task<IActionResult> Update(Guid userId, [FromBody] UpdateUserRequest request, CancellationToken ct)
        => Ok(await mediator.Send(new UpdateUserCommand(userId, request.DisplayName, request.IsAdmin, request.IsDisabled), ct));

    [HttpPost("{userId:guid}/reset-password")]
    public async Task<IActionResult> ResetPassword(Guid userId, [FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        await mediator.Send(new ResetPasswordCommand(userId, request.NewPassword), ct);
        return NoContent();
    }
}
