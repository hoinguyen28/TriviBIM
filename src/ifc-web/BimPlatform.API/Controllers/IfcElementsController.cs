using BimPlatform.Application.IfcElements.Queries.GetIfcElement;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/elements")]
[Authorize]
public class IfcElementsController : ControllerBase
{
    private readonly IMediator _mediator;

    public IfcElementsController(IMediator mediator) => _mediator = mediator;

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new GetIfcElementQuery(id), ct));
}
