using BimPlatform.API.Authentication;
using BimPlatform.Application.IfcElements.Queries.GetIfcElement;
using BimPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId:guid}/elements")]
public class IfcElementsController : ControllerBase
{
    private readonly IMediator _mediator;

    public IfcElementsController(IMediator mediator) => _mediator = mediator;

    [HttpGet("{id:guid}")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetById(Guid projectId, Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new GetIfcElementQuery(projectId, id), ct));
}
