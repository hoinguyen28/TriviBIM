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

    string GetAbsolutePath(string storagePath);
}
