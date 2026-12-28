using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Application.ModelVersions.Services;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Application.ModelVersions.Commands.ParseModelVersion;

/// <summary>The version can be deleted at any moment; then the work just ends.</summary>
public class ParseModelVersionCommandHandler(
    IModelVersionRepository versions,
    IParseJobRepository jobs,
    IIfcModelRepository contents,
    IIfcElementRepository elements,
    VersionFileParser parser,
    IOutageCheck outages,
    ILogger<ParseModelVersionCommandHandler> logger)
    : IRequestHandler<ParseModelVersionCommand>
{
    private const int MaxRuns = 3;

    public async Task Handle(ParseModelVersionCommand request, CancellationToken ct)
    {
        var versionId = request.Job.VersionId;
        if (await versions.GetByIdAsync(versionId, ct) is not { } version) return;

        try
        {
            if (request.Job.Runs > MaxRuns) throw new VersionParseException(ParseFailures.Interrupted);
            var count = await StoreAsync(versionId, await parser.ParseAsync(version, ct), ct);
            await jobs.CompleteAsync(versionId, ct);
            logger.LogInformation("Read version {VersionId}: {ElementCount} elements", versionId, count);
        }
        catch (VersionParseException ex)
        {
            await FailAsync(versionId, ex.Message, ex, ct);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested && ex is not (IOException or UnauthorizedAccessException))
        {
            if (await versions.GetByIdAsync(versionId, ct) is null)
                logger.LogInformation("Version {VersionId} was deleted while it was read", versionId);
            else if (outages.IsOutage(ex))
                throw;
            else
                await FailAsync(versionId, ParseFailures.NotStored, ex, ct);
        }
    }

    private async Task<int> StoreAsync(Guid versionId, ParsedIfcData parsed, CancellationToken ct)
    {
        // An interrupted reading may have left a part.
        await contents.DeleteOfVersionAsync(versionId, ct);

        var selected = IfcContentFactory.SelectElements(parsed.Elements);
        var model = await contents.AddAsync(IfcContentFactory.CreateModel(versionId, parsed, selected.Count), ct);
        await elements.AddRangeAsync(model.Id, selected.Select(e => IfcContentFactory.CreateElement(model.Id, e)), ct);
        return selected.Count;
    }

    private async Task FailAsync(Guid versionId, string message, Exception cause, CancellationToken ct)
    {
        logger.LogError(cause, "Version {VersionId} cannot be read", versionId);
        await contents.DeleteOfVersionAsync(versionId, ct);
        await jobs.FailAsync(versionId, message, ct);
    }
}
