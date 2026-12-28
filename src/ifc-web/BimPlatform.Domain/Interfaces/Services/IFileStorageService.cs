namespace BimPlatform.Domain.Interfaces.Services;

public interface IFileStorageService
{
    /// <summary>A path that no other file has or had.</summary>
    string NewPath();

    FileStream Create(string storagePath);

    /// <summary>Throws <see cref="FileNotFoundException"/>. The open file does not block its deletion.</summary>
    FileStream OpenRead(string storagePath);

    /// <summary>Does nothing when the file does not exist. Throws when the storage cannot be reached.</summary>
    void Delete(string storagePath);

    /// <summary>
    /// True when the storage cannot be reached. An empty folder counts as that: it is what a disk that is not mounted
    /// leaves, or what a start of the server without the storage has created. A missing file is then not lost.
    /// </summary>
    bool IsAway();

    string GetAbsolutePath(string storagePath);
}
