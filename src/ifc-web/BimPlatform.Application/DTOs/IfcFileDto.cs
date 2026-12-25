namespace BimPlatform.Application.DTOs;

public record IfcFileDto(
    Guid Id,
    Guid ProjectId,
    string OriginalFileName,
    long SizeInBytes,
    string SizeHumanReadable,
    string Status,
    string? ParseErrorMessage,
    DateTime CreatedAt,
    DateTime? UpdatedAt); 
