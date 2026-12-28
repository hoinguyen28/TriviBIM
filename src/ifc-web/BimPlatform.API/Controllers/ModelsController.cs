using BimPlatform.API.Authentication;
using BimPlatform.API.Requests;
using BimPlatform.Application.Models.Commands.CreateModel;
using BimPlatform.Application.Models.Commands.DeleteModel;
using BimPlatform.Application.Models.Commands.RenameModel;
using BimPlatform.Application.Models.Queries.GetModel;
using BimPlatform.Application.Models.Queries.GetModels;
using BimPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId:guid}/models")]
public class ModelsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetAll(Guid projectId, CancellationToken ct)
        => Ok(await mediator.Send(new GetModelsQuery(projectId), ct));

    [HttpGet("{modelId:guid}")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetById(Guid projectId, Guid modelId, CancellationToken ct)
        => Ok(await mediator.Send(new GetModelQuery(projectId, modelId), ct));

    [HttpPost]
    [RequireProjectRight(ProjectRight.UploadFiles)]
    public async Task<IActionResult> Create(Guid projectId, [FromBody] SaveModelRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new CreateModelCommand(projectId, request.Name), ct);
        return CreatedAtAction(nameof(GetById), new { projectId, modelId = result.Id }, result);
    }

    [HttpPut("{modelId:guid}")]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> Rename(Guid projectId, Guid modelId, [FromBody] SaveModelRequest request, CancellationToken ct)
        => Ok(await mediator.Send(new RenameModelCommand(projectId, modelId, request.Name), ct));

    [HttpDelete("{modelId:guid}")]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> Delete(Guid projectId, Guid modelId, CancellationToken ct)
    {
        await mediator.Send(new DeleteModelCommand(projectId, modelId), ct);
        return NoContent();
    }
}
