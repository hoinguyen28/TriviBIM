using BimPlatform.Domain.ValueObjects;

namespace BimPlatform.Domain.Entities;

/// <summary>An accepted upload that has no number yet.</summary>
public record NewModelVersion(
    Guid ProjectId,
    Guid ModelId,
    string FileName,
    FilePath StoragePath,
    FileSize SizeInBytes,
    string Sha256,
    string Note,
    Guid UploadedById);
