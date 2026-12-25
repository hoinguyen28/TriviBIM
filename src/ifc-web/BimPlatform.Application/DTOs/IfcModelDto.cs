namespace BimPlatform.Application.DTOs;

public record IfcModelDto(
    Guid Id,
    Guid IfcFileId,
    string SchemaVersion,
    string? ProjectName,
    string? SiteName,
    string? BuildingName,
    int ElementCount,
    DateTime CreatedAt); 
