namespace BimPlatform.Domain.Entities;

/// <summary>
/// A stored file that no version uses. Every file is written down here before it is created and again, in the same
/// transaction, when its version is deleted. So a crash at any moment leaves no unknown file.
/// </summary>
public class UnusedFile
{
    public string StoragePath { get; private set; } = default!;

    /// <summary>An upload is writing the file. Otherwise it can be deleted.</summary>
    public bool IsReserved { get; private set; }

    private UnusedFile() { }

    public UnusedFile(string storagePath, bool isReserved)
    {
        StoragePath = storagePath;
        IsReserved = isReserved;
    }
}
