using BimPlatform.Domain.Entities;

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
    DateTime? UpdatedAt)
{
    public static IfcFileDto From(IfcFile f) => new(
        f.Id, f.ProjectId, f.OriginalFileName,
        f.SizeInBytes.Value, f.SizeInBytes.ToHumanReadable(),
        f.Status.ToString(), f.ParseErrorMessage,
        f.CreatedAt, f.UpdatedAt);
}
