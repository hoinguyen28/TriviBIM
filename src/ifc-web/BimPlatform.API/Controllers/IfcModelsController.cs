using BimPlatform.API.Authentication;
using BimPlatform.Application.IfcModels.Queries.GetIfcElements;
using BimPlatform.Application.IfcModels.Queries.GetIfcModel;
using BimPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId:guid}/models/{modelId:guid}/versions/{versionId:guid}/content")]
public class IfcModelsController : ControllerBase
{
    private readonly IMediator _mediator;

    public IfcModelsController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetModel(Guid projectId, Guid modelId, Guid versionId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetIfcModelQuery(projectId, modelId, versionId), ct));

    [HttpGet("elements")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetElements(
        Guid projectId,
        Guid modelId,
        Guid versionId,
        [FromQuery] string? type,
        [FromQuery] string? storey,
        [FromQuery] string? search,
        [FromQuery] string? tag,
        [FromQuery] string? globalId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50,
        CancellationToken ct = default)
    {
        var result = await _mediator.Send(
            new GetIfcElementsQuery(projectId, modelId, versionId, type, storey, search, tag ?? BlankTag(), globalId, page, pageSize), ct);
        return Ok(result);
    }

    // ASP.NET turns a blank query value into null, but a blank tag is one that an element can have.
    private string? BlankTag() => Request.Query["tag"].FirstOrDefault();
}
