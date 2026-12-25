using BimPlatform.Domain.ValueObjects;

namespace BimPlatform.Domain.Interfaces.Services;

public interface IIfcParserService
{
    Task<ParsedIfcData> ParseAsync(string filePath, CancellationToken ct = default);
}

public record ParsedIfcData(
    string SchemaVersion,
    string? ProjectName,
    string? SiteName,
    string? BuildingName,
    IReadOnlyList<ParsedIfcElement> Elements);

public record ParsedIfcElement(
    string GlobalId,
    string Name,
    string? Description,
    string IfcType,
    string? StoreyName,
    ElementBoundingBox? BoundingBox,
    IReadOnlyList<ParsedPropertySet> PropertySets);

public record ParsedPropertySet(
    string SetName,
    string PropertyName,
    string? Value,
    string? Unit,
    string DataType);
