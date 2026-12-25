using BimPlatform.Application.IfcModels.Queries.GetIfcElements;
using BimPlatform.Application.IfcModels.Queries.GetIfcModel;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/ifc-files/{ifcFileId:guid}/model")]
[Authorize]
public class IfcModelsController : ControllerBase
{
    private readonly IMediator _mediator;

    public IfcModelsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    public async Task<IActionResult> GetModel(Guid ifcFileId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetIfcModelQuery(ifcFileId), ct));

    [HttpGet("elements")]
    public async Task<IActionResult> GetElements(
        Guid ifcFileId,
        [FromQuery] string? type,
        [FromQuery] string? storey,
        [FromQuery] string? search,
        [FromQuery] string? globalId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var model = await _mediator.Send(new GetIfcModelQuery(ifcFileId), ct);
        var result = await _mediator.Send(
            new GetIfcElementsQuery(model.Id, type, storey, search, globalId, page, pageSize), ct);
        return Ok(result);
    }
}
