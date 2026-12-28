using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Application.ModelVersions.Commands.ParseModelVersion;

/// <summary>The version can be deleted at any moment; then the work just ends.</summary>
public class ParseModelVersionCommandHandler(
    IModelVersionRepository versions,
    IIfcModelRepository contents,
    IIfcElementRepository elements,
    IIfcParserService parser,
    IFileStorageService storage,
    ILogger<ParseModelVersionCommandHandler> logger)
    : IRequestHandler<ParseModelVersionCommand>
{
    public async Task Handle(ParseModelVersionCommand request, CancellationToken ct)
    {
        var version = await versions.GetByIdAsync(request.VersionId, ct);
        if (version is null || !await versions.TrySetStatusAsync(version.Id, ModelVersionStatus.Parsing, ct: ct))
            return;

        try
        {
            var parsed = await parser.ParseAsync(storage.GetAbsolutePath(version.StoragePath.Value), ct);
            await StoreAsync(version.Id, parsed, ct);
            await versions.TrySetStatusAsync(version.Id, ModelVersionStatus.Parsed, ct: ct);
            logger.LogInformation("Read version {VersionId}: {ElementCount} elements", version.Id, parsed.Elements.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            await contents.DeleteOfVersionAsync(version.Id, ct);
            if (await versions.TrySetStatusAsync(version.Id, ModelVersionStatus.Failed, ex.Message, ct))
                logger.LogError(ex, "Failed to read version {VersionId}", version.Id);
            else
                logger.LogInformation("Version {VersionId} was deleted while it was read", version.Id);
        }
    }

    private async Task StoreAsync(Guid versionId, ParsedIfcData parsed, CancellationToken ct)
    {
        var model = new IfcModel(versionId, parsed.SchemaVersion, parsed.ProjectName, parsed.SiteName, parsed.BuildingName);
        await contents.AddAsync(model, ct);
        await elements.AddRangeAsync(model.Id, parsed.Elements.Select(e => CreateElement(model.Id, e)), ct);
        model.SetElementCount(parsed.Elements.Count);
        await contents.UpdateAsync(model, ct);
    }

    private static (IfcElement, IList<PropertySet>) CreateElement(Guid modelId, ParsedIfcElement e)
    {
        var element = new IfcElement(modelId, new GlobalId(e.GlobalId), e.Name, e.Description,
            MapElementType(e.IfcType), e.IfcType, e.StoreyName, e.BoundingBox);
        return (element, e.PropertySets
            .Select(ps => new PropertySet(element.Id, ps.SetName, ps.PropertyName, ps.Value, ps.Unit, ps.DataType)).ToList());
    }

    private static IfcElementType MapElementType(string ifcType) => ifcType.ToUpperInvariant() switch
    {
        "IFCWALL" or "IFCWALLSTANDARDCASE" or "IFCWALLTYPE" => IfcElementType.Wall,
        "IFCDOOR" or "IFCDOORTYPE" => IfcElementType.Door,
        "IFCWINDOW" or "IFCWINDOWTYPE" => IfcElementType.Window,
        "IFCSLAB" or "IFCSLABTYPE" => IfcElementType.Slab,
        "IFCCOLUMN" or "IFCCOLUMNTYPE" => IfcElementType.Column,
        "IFCBEAM" or "IFCBEAMTYPE" => IfcElementType.Beam,
        "IFCSTAIR" or "IFCSTAIRTYPE" or "IFCSTAIRFLIGHT" => IfcElementType.Stair,
        "IFCRAILING" or "IFCRAILINGTYPE" => IfcElementType.Railing,
        "IFCSPACE" or "IFCSPACETYPE" => IfcElementType.Space,
        "IFCROOF" or "IFCROOFTYPE" => IfcElementType.Roof,
        "IFCCOVERING" or "IFCCOVERINGTYPE" => IfcElementType.Covering,
        "IFCFURNITURE" or "IFCFURNITURETYPE" => IfcElementType.Furniture,
        "IFCOPENINGELEMENT" => IfcElementType.Opening,
        _ => IfcElementType.Other
    };
}
