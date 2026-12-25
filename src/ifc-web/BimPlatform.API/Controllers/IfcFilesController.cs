using BimPlatform.API.Authentication;
using BimPlatform.Application.IfcFiles.Commands.DeleteIfcFile;
using BimPlatform.Application.IfcFiles.Commands.UploadIfcFile;
using BimPlatform.Application.IfcFiles.Queries.DownloadIfcFile;
using BimPlatform.Application.IfcFiles.Queries.GetIfcFile;
using BimPlatform.Application.IfcFiles.Queries.GetIfcFiles;
using BimPlatform.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.API.Controllers;

[ApiController]
[Route("api/v1/projects/{projectId:guid}/ifc-files")]
public class IfcFilesController : ControllerBase
{
    private readonly IMediator _mediator;

    public IfcFilesController(IMediator mediator) => _mediator = mediator;

    [HttpGet]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetAll(Guid projectId, CancellationToken ct)
        => Ok(await _mediator.Send(new GetIfcFilesQuery(projectId), ct));

    [HttpGet("{id:guid}")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> GetById(Guid projectId, Guid id, CancellationToken ct)
        => Ok(await _mediator.Send(new GetIfcFileQuery(projectId, id), ct));

    [HttpPost]
    [RequireProjectRight(ProjectRight.UploadFiles)]
    [DisableRequestSizeLimit]
    [RequestFormLimits(MultipartBodyLengthLimit = 500_000_000)]
    public async Task<IActionResult> Upload(Guid projectId, IFormFile file, CancellationToken ct)
    {
        var command = new UploadIfcFileCommand(
            projectId, file.FileName, file.OpenReadStream(), file.Length);

        var result = await _mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { projectId, id = result.Id }, result);
    }

    [HttpDelete("{id:guid}")]
    [RequireProjectRight(ProjectRight.Manage)]
    public async Task<IActionResult> Delete(Guid projectId, Guid id, CancellationToken ct)
    {
        await _mediator.Send(new DeleteIfcFileCommand(projectId, id), ct);
        return NoContent();
    }

    [HttpGet("{id:guid}/download")]
    [RequireProjectRight(ProjectRight.Read)]
    public async Task<IActionResult> Download(Guid projectId, Guid id, CancellationToken ct)
    {
        var result = await _mediator.Send(new DownloadIfcFileQuery(projectId, id), ct);
        return File(result.Stream, "application/octet-stream", result.FileName);
    }
}
