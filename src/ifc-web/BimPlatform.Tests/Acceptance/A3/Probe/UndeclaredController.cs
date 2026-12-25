using Microsoft.AspNetCore.Mvc;

namespace BimPlatform.Tests.Acceptance.A3.Probe;

/// <summary>Endpoints of a careless developer: below a project, but silent about the right they need.</summary>
[ApiController]
[Route("api/v1/projects")]
public sealed class UndeclaredController : ControllerBase
{
    private static int _runs;

    public static int Runs => _runs;

    [HttpGet("{projectId:guid}/undeclared")]
    [HttpPost("{projectId:guid}/undeclared")]
    [HttpPut("{projectId:guid}/undeclared/{innerId:guid}")]
    [HttpDelete("{projectId:guid}/undeclared/{innerId:guid}")]
    [HttpGet("{id:guid}/undeclared-other-name")]
    [HttpGet("{project}/undeclared-text")]
    public IActionResult Run()
    {
        Interlocked.Increment(ref _runs);
        return Ok(new { secret = "project data" });
    }
}
