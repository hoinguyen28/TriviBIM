using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Domain.ValueObjects;
using Microsoft.Extensions.Logging;
using Xbim.Ifc;
using Xbim.Ifc4.Interfaces;

namespace BimPlatform.Infrastructure.Services;

public class XbimIfcParserService : IIfcParserService
{
    private readonly ILogger<XbimIfcParserService> _logger;

    public XbimIfcParserService(ILogger<XbimIfcParserService> logger)
        => _logger = logger;

    public Task<ParsedIfcData> ParseAsync(string filePath, CancellationToken ct = default)
    {
        return Task.Run(() =>
        {
            _logger.LogInformation("Opening IFC file: {FilePath}", filePath);

            using var model = IfcStore.Open(filePath);
            var schema = model.SchemaVersion.ToString();

            var project = model.Instances.FirstOrDefault<IIfcProject>();
            string? siteName = null, buildingName = null;

            if (project != null)
            {
                var decomposition = project.IsDecomposedBy.SelectMany(r => r.RelatedObjects);
                var site = decomposition.OfType<IIfcSite>().FirstOrDefault();
                siteName = site?.Name?.ToString();

                var buildingDecomposition = site?.IsDecomposedBy.SelectMany(r => r.RelatedObjects)
                    ?? decomposition;
                var building = buildingDecomposition.OfType<IIfcBuilding>().FirstOrDefault();
                buildingName = building?.Name?.ToString();
            }

            var elements = new List<ParsedIfcElement>();
            var seenGlobalIds = new HashSet<string>(StringComparer.Ordinal);

            foreach (var element in model.Instances.OfType<IIfcElement>())
            {
                ct.ThrowIfCancellationRequested();

                var globalId = element.GlobalId.ToString();
                if (string.IsNullOrWhiteSpace(globalId) || globalId.Length != 22)
                    continue;
                if (!seenGlobalIds.Add(globalId))
                    continue;

                var propertySets = ExtractPropertySets(element);
                var storeyName = GetStoreyName(element);
                var ifcType = element.GetType().Name.ToUpperInvariant();

                elements.Add(new ParsedIfcElement(
                    globalId,
                    element.Name?.ToString() ?? "Unnamed",
                    element.Description?.ToString(),
                    ifcType,
                    storeyName,
                    null, // BoundingBox requires Xbim.Geometry — add later
                    propertySets));
            }

            _logger.LogInformation("Parsed {Count} elements from IFC file", elements.Count);

            return new ParsedIfcData(
                schema,
                project?.Name?.ToString(),
                siteName,
                buildingName,
                elements);
        }, ct);
    }

    private static IReadOnlyList<ParsedPropertySet> ExtractPropertySets(IIfcElement element)
    {
        var result = new List<ParsedPropertySet>();

        foreach (var relDefines in element.IsDefinedBy)
        {
            if (relDefines.RelatingPropertyDefinition is not IIfcPropertySet pset)
                continue;

            var setName = pset.Name?.ToString() ?? "Unknown";

            foreach (var prop in pset.HasProperties.OfType<IIfcPropertySingleValue>())
            {
                var propName = prop.Name.ToString();
                var rawValue = prop.NominalValue;
                var (value, unit, dataType) = ExtractValue(rawValue);

                result.Add(new ParsedPropertySet(setName, propName, value, unit, dataType));
            }
        }

        return result;
    }

    private static (string? Value, string? Unit, string DataType) ExtractValue(IIfcValue? rawValue)
    {
        if (rawValue is null)
            return (null, null, "null");

        var typeName = rawValue.GetType().Name.ToUpperInvariant();
        var strValue = rawValue.ToString();
        if (strValue?.Length > 2000)
            strValue = strValue[..2000];

        if (typeName.Contains("BOOLEAN")) return (strValue?.ToLower(), null, "bool");
        if (typeName.Contains("INTEGER")) return (strValue, null, "integer");
        if (typeName.Contains("REAL") || typeName.Contains("MEASURE") || typeName.Contains("RATIO")
            || typeName.Contains("ANGLE") || typeName.Contains("PARAMETER"))
            return (strValue, InferUnit(typeName), "double");
        return (strValue, null, "string");
    }

    private static string? InferUnit(string typeName) => typeName switch
    {
        var t when t.Contains("LENGTH") => "m",
        var t when t.Contains("AREA") => "m²",
        var t when t.Contains("VOLUME") => "m³",
        var t when t.Contains("MASS") => "kg",
        _ => null
    };

    private static string? GetStoreyName(IIfcElement element)
    {
        foreach (var contained in element.ContainedInStructure)
        {
            var structure = contained.RelatingStructure;
            if (structure is IIfcBuildingStorey storey)
                return storey.Name?.ToString();
        }
        return null;
    }
}
