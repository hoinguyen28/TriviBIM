using BimPlatform.Domain.Common;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.ValueObjects;

namespace BimPlatform.Domain.Entities;

/// <summary>One uploaded IFC file. Only its status changes after the upload.</summary>
public class ModelVersion : BaseEntity
{
    public Guid ModelId { get; private set; }
    public int Number { get; private set; }
    public string FileName { get; private set; } = default!;
    public FilePath StoragePath { get; private set; } = default!;
    public FileSize SizeInBytes { get; private set; } = default!;

    /// <summary>Lower-case hex. Empty only for a file from before the hash was stored that cannot be read.</summary>
    public string Sha256 { get; private set; } = default!;

    public string Note { get; private set; } = default!;

    /// <summary>Null for files from before the uploader was stored.</summary>
    public Guid? UploadedById { get; private set; }

    public ModelVersionStatus Status { get; private set; }
    public string? ParseErrorMessage { get; private set; }

    public Model Model { get; private set; } = default!;
    public UserAccount? UploadedBy { get; private set; }
    public IfcModel? Content { get; private set; }

    private ModelVersion() { }

    public ModelVersion(int number, NewModelVersion upload)
    {
        Number = number;
        ModelId = upload.ModelId;
        FileName = upload.FileName;
        StoragePath = upload.StoragePath;
        SizeInBytes = upload.SizeInBytes;
        Sha256 = upload.Sha256;
        Note = upload.Note;
        UploadedById = upload.UploadedById;
        Status = ModelVersionStatus.Uploaded;
    }
}
