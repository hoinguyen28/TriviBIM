using BimPlatform.Domain.Common;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.ValueObjects;

namespace BimPlatform.Domain.Entities;

public class IfcFile : BaseEntity
{
    public Guid ProjectId { get; private set; }
    public string OriginalFileName { get; private set; } = default!;
    public FilePath StoragePath { get; private set; } = default!;
    public FileSize SizeInBytes { get; private set; } = default!;
    public IfcFileStatus Status { get; private set; }
    public string? ParseErrorMessage { get; private set; }

    public Project Project { get; private set; } = default!;
    public IfcModel? Model { get; private set; }

    private IfcFile() { }

    public IfcFile(Guid projectId, string originalFileName, FilePath storagePath, FileSize sizeInBytes)
    {
        ProjectId = projectId;
        OriginalFileName = originalFileName;
        StoragePath = storagePath;
        SizeInBytes = sizeInBytes;
        Status = IfcFileStatus.Uploaded;
    }

    public void MarkAsParsing()
    {
        Status = IfcFileStatus.Parsing;
        SetUpdated();
    }

    public void MarkAsParsed()
    {
        Status = IfcFileStatus.Parsed;
        ParseErrorMessage = null;
        SetUpdated();
    }

    public void MarkAsFailed(string errorMessage)
    {
        Status = IfcFileStatus.Failed;
        ParseErrorMessage = errorMessage;
        SetUpdated();
    }
}
