using BimPlatform.Domain.Entities;

namespace BimPlatform.Application.DTOs;

public record ModelVersionDto(
    Guid Id,
    Guid ModelId,
    int Number,
    string FileName,
    long SizeInBytes,
    string Sha256,
    string Note,
    string Status,
    string? ParseErrorMessage,
    UploaderDto? UploadedBy,
    DateTime CreatedAt)
{
    public static ModelVersionDto From(ModelVersion v) => new(
        v.Id, v.ModelId, v.Number, v.FileName, v.SizeInBytes.Value, v.Sha256, v.Note,
        v.Status.ToString(), v.ParseErrorMessage,
        v.UploadedBy is { } user ? new UploaderDto(user.Id, user.DisplayName) : null,
        v.CreatedAt);
}
