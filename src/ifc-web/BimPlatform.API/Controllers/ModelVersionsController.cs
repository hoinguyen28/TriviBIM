using BimPlatform.API.Authentication;
using BimPlatform.API.Requests.Uploads;
using BimPlatform.Application.Models.Queries.GetModel;
using BimPlatform.Application.ModelVersions.Commands.DeleteModelVersion;
using BimPlatform.Application.ModelVersions.Commands.UploadModelVersion;
using BimPlatform.Application.ModelVersions.Queries.DownloadModelVersion;
using BimPlatform.Application.ModelVersions.Queries.GetModelVersion;
using BimPlatform.Application.ModelVersions.Queries.GetModelVersions;
using BimPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId:guid}/models/{modelId:guid}/versions")]
public class ModelVersionsController(IMediator mediator) : ControllerBase
{
    [HttpGet]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetAll(Guid projectId, Guid modelId, CancellationToken ct)
        => Ok(await mediator.Send(new GetModelVersionsQuery(projectId, modelId), ct));

    [HttpGet("{versionId:guid}")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetById(Guid projectId, Guid modelId, Guid versionId, CancellationToken ct)
        => Ok(await mediator.Send(new GetModelVersionQuery(projectId, modelId, versionId), ct));

    [HttpPost]
    [RequireProjectRight(ProjectRight.UploadFiles)]
    [StreamedForm]
    public async Task<IActionResult> Upload(
        Guid projectId, Guid modelId, [FromServices] VersionFormReader forms, CancellationToken ct)
    {
        // Before the file is read: nobody should send 500 MB to a model that does not exist.
        await mediator.Send(new GetModelQuery(projectId, modelId), ct);

        await using var form = await forms.ReadAsync(Request, ct);
        var result = await mediator.Send(new UploadModelVersionCommand(projectId, modelId, form.FileName, form.File, form.Note), ct);
        return CreatedAtAction(nameof(GetById), new { projectId, modelId, versionId = result.Id }, result);
    }

    [HttpDelete("{versionId:guid}")]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> Delete(Guid projectId, Guid modelId, Guid versionId, CancellationToken ct)
    {
        await mediator.Send(new DeleteModelVersionCommand(projectId, modelId, versionId), ct);
        return NoContent();
    }

    [HttpGet("{versionId:guid}/download")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> Download(Guid projectId, Guid modelId, Guid versionId, CancellationToken ct)
    {
        var result = await mediator.Send(new DownloadModelVersionQuery(projectId, modelId, versionId), ct);
        return File(result.Stream, "application/octet-stream", result.FileName);
    }
}
