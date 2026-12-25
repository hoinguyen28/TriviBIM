using BimPlatform.API.Authentication;
using BimPlatform.API.Requests;
using BimPlatform.Application.ProjectMembers.Commands.AddProjectMember;
using BimPlatform.Application.ProjectMembers.Commands.ChangeProjectMemberRole;
using BimPlatform.Application.ProjectMembers.Commands.RemoveProjectMember;
using BimPlatform.Application.ProjectMembers.Queries.GetProjectMembers;
using BimPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId:guid}/members")]
public class ProjectMembersController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetAll(Guid projectId, CancellationToken ct)
        => Ok(await mediator.Send(new GetProjectMembersQuery(projectId), ct));

    [HttpPost]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> Add(Guid projectId, [FromBody] AddProjectMemberRequest request, CancellationToken ct)
        => StatusCode(StatusCodes.Status201Created,
            await mediator.Send(new AddProjectMemberCommand(projectId, request.Username, request.Role), ct));

    [HttpPut("{userId:guid}")]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> ChangeRole(
        Guid projectId, Guid userId, [FromBody] ChangeProjectMemberRoleRequest request, CancellationToken ct)
        => Ok(await mediator.Send(new ChangeProjectMemberRoleCommand(projectId, userId, request.Role), ct));

    [HttpDelete("{userId:guid}")]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> Remove(Guid projectId, Guid userId, CancellationToken ct)
    {
        await mediator.Send(new RemoveProjectMemberCommand(projectId, userId), ct);
        return NoContent();
    }
}
