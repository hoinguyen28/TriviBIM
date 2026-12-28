using BimPlatform.Domain.ValueObjects;

namespace BimPlatform.Domain.Interfaces.Services;

public interface IIfcParserService
{
    /// <summary>
    /// The texts are those of the file, with any length and any characters. An error of the stream itself is thrown
    /// unchanged; every other exception means that the content is not readable.
    /// </summary>
    Task<ParsedIfcData> ParseAsync(Stream file, CancellationToken ct = default);
}

/// <param name="Elements">In the order of the file, also with invalid or repeated GlobalIds.</param>
public record ParsedIfcData(
    string SchemaVersion,
    string? ProjectName,
    string? SiteName,
    string? BuildingName,
    IReadOnlyList<ParsedIfcElement> Elements);

public record ParsedIfcElement(
    string GlobalId,
    string? Name,
    string? Description,
    string IfcType,
    string? Tag,
    string? LongName,
    string? StoreyName,
    ElementBoundingBox? BoundingBox,
    IReadOnlyList<ParsedPropertySet> PropertySets);

public record ParsedPropertySet(
    string SetName,
    string PropertyName,
    string? Value,
    string? Unit,
    string DataType);
