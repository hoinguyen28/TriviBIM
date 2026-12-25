namespace BimPlatform.Application.DTOs;

public record ProjectDto(
    Guid Id,
    string Name,
    string Description,
    string OwnerId,
    int IfcFileCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
