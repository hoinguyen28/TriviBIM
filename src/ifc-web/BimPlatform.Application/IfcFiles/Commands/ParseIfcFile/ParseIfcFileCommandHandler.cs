using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Domain.ValueObjects;
using MediatR;
using Microsoft.Extensions.Logging;

namespace BimPlatform.Application.IfcFiles.Commands.ParseIfcFile;

public class ParseIfcFileCommandHandler : IRequestHandler<ParseIfcFileCommand>
{
    private readonly IIfcFileRepository _ifcFileRepository;
    private readonly IIfcModelRepository _modelRepository;
    private readonly IIfcElementRepository _elementRepository;
    private readonly IIfcParserService _parser;
    private readonly IFileStorageService _fileStorage;
    private readonly ILogger<ParseIfcFileCommandHandler> _logger;

    public ParseIfcFileCommandHandler(
        IIfcFileRepository ifcFileRepository,
        IIfcModelRepository modelRepository,
        IIfcElementRepository elementRepository,
        IIfcParserService parser,
        IFileStorageService fileStorage,
        ILogger<ParseIfcFileCommandHandler> logger)
    {
        _ifcFileRepository = ifcFileRepository;
        _modelRepository = modelRepository;
        _elementRepository = elementRepository;
        _parser = parser;
        _fileStorage = fileStorage;
        _logger = logger;
    }

    public async Task Handle(ParseIfcFileCommand request, CancellationToken ct)
    {
        var ifcFile = await _ifcFileRepository.GetByIdAsync(request.IfcFileId, ct)
            ?? throw new IfcFileNotFoundException(request.IfcFileId);

        ifcFile.MarkAsParsing();
        await _ifcFileRepository.UpdateAsync(ifcFile, ct);

        try
        {
            var absolutePath = _fileStorage.GetAbsolutePath(ifcFile.StoragePath.Value);
            var parsed = await _parser.ParseAsync(absolutePath, ct);

            var model = new IfcModel(
                ifcFile.Id,
                parsed.SchemaVersion,
                parsed.ProjectName,
                parsed.SiteName,
                parsed.BuildingName);

            await _modelRepository.AddAsync(model, ct);

            var elements = parsed.Elements.Select(e =>
            {
                var element = new IfcElement(
                    model.Id,
                    new GlobalId(e.GlobalId),
                    e.Name,
                    e.Description,
                    MapElementType(e.IfcType),
                    e.IfcType,
                    e.StoreyName,
                    e.BoundingBox);

                var propertySets = e.PropertySets.Select(ps =>
                    new PropertySet(element.Id, ps.SetName, ps.PropertyName, ps.Value, ps.Unit, ps.DataType));

                return (element, propertySets);
            }).ToList();

            var allElements = elements.Select(x => x.element).ToList();

            await _elementRepository.AddRangeAsync(
                elements.Select(x => (x.element, (IList<PropertySet>)x.propertySets.ToList())), ct);

            model.SetElementCount(allElements.Count);
            await _modelRepository.UpdateAsync(model, ct);

            ifcFile.MarkAsParsed();
            await _ifcFileRepository.UpdateAsync(ifcFile, ct);

            _logger.LogInformation("Successfully parsed IFC file {FileId}: {ElementCount} elements", ifcFile.Id, allElements.Count);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Failed to parse IFC file {FileId}", ifcFile.Id);
            ifcFile.MarkAsFailed(ex.Message);
            await _ifcFileRepository.UpdateAsync(ifcFile, ct);
        }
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
