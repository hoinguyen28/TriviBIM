using BimPlatform.API.Authentication;
using BimPlatform.Application.IfcModels.Queries.GetIfcElements;
using BimPlatform.Application.IfcModels.Queries.GetIfcModel;
using BimPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId:guid}/ifc-files/{ifcFileId:guid}/model")]
public class IfcModelsController : ControllerBase
{
    private readonly IMediator _mediator;

    public IfcModelsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetModel(Guid projectId, Guid ifcFileId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetIfcModelQuery(projectId, ifcFileId), ct));

    [HttpGet("elements")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetElements(
        Guid projectId,
        Guid ifcFileId,
        [FromQuery] string? type,
        [FromQuery] string? storey,
        [FromQuery] string? search,
        [FromQuery] string? globalId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await _mediator.Send(
            new GetIfcElementsQuery(projectId, ifcFileId, type, storey, search, globalId, page, pageSize), ct);
        return Ok(result);
    }
}
