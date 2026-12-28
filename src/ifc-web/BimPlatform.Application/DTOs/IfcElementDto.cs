namespace BimPlatform.Application.DTOs;

public record IfcElementDto(
    Guid Id,
    string GlobalId,
    string Name,
    string? Description,
    string ElementType,
    string IfcType,
    string? StoreyName,
    string? Tag,
    string? LongName);

public record BoundingBoxDto(
    double MinX, double MinY, double MinZ,
    double MaxX, double MaxY, double MaxZ);

public record IfcElementDetailDto(
    Guid Id,
    string GlobalId,
    string Name,
    string? Description,
    string ElementType,
    string IfcType,
    string? StoreyName,
    string? Tag,
    string? LongName,
    BoundingBoxDto? BoundingBox,
    IReadOnlyList<PropertySetGroupDto> PropertySets);

public record PropertySetGroupDto(
    string SetName,
    IReadOnlyList<PropertyDto> Properties);

public record PropertyDto(
    string Name,
    string? Value,
    string? Unit,
    string DataType);
