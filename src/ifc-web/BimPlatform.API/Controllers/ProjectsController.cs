using BimPlatform.API.Authentication;
using BimPlatform.API.Requests;
using BimPlatform.Application.Projects.Commands.CreateProject;
using BimPlatform.Application.Projects.Commands.DeleteProject;
using BimPlatform.Application.Projects.Commands.UpdateProject;
using BimPlatform.Application.Projects.Queries.GetProject;
using BimPlatform.Application.Projects.Queries.GetProjects;
using BimPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/projects")]
[Authorize]
public class ProjectsController : ControllerBase
{
    private readonly IMediator _mediator;

    public ProjectsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken ct)
        => Ok(await _mediator.Send(new GetProjectsQuery(), ct));

    [HttpGet("{projectId:guid}")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetById(Guid projectId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetProjectQuery(projectId), ct));

    [HttpPost]
    [Authorize(AuthorizationPolicies.Administrator)]
    public async Task<IActionResult> Create([FromBody] CreateProjectCommand command, CancellationToken ct)
    {
        var result = await _mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { projectId = result.Id }, result);
    }

    [HttpPut("{projectId:guid}")]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> Update(Guid projectId, [FromBody] UpdateProjectRequest request, CancellationToken ct)
    {
        await _mediator.Send(new UpdateProjectCommand(projectId, request.Name, request.Description), ct);
        return NoContent();
    }

    [HttpDelete("{projectId:guid}")]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> Delete(Guid projectId, CancellationToken ct)
    {
        await _mediator.Send(new DeleteProjectCommand(projectId), ct);
        return NoContent();
    }
}
