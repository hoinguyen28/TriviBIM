using BimPlatform.Domain.Interfaces.Services;
using Microsoft.Extensions.Configuration;

namespace BimPlatform.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private const int BufferSize = 81920;

    private readonly string _basePath;

    public LocalFileStorageService(IConfiguration config)
    {
        _basePath = config["Storage:BasePath"]
            ?? Path.Combine(AppContext.BaseDirectory, "storage");
        Directory.CreateDirectory(_basePath);
    }

    // Nothing of the request is in the path. The subfolders keep single folders small and are never removed.
    public string NewPath()
    {
        var name = Guid.NewGuid().ToString("N");
        return $"versions/{name[..2]}/{name}.ifc";
    }

    public FileStream Create(string storagePath)
    {
        // Creating it here would hide that the real storage is not connected.
        if (!Directory.Exists(_basePath))
            throw new DirectoryNotFoundException("The storage folder cannot be reached.");
        var fullPath = GetAbsolutePath(storagePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        return new FileStream(fullPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, BufferSize, useAsync: true);
    }

    // On Windows an open download would otherwise block the deletion of the file.
    public FileStream OpenRead(string storagePath)
        => new(GetAbsolutePath(storagePath), FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete, BufferSize, useAsync: true);

    public void Delete(string storagePath)
    {
        try
        {
            File.Delete(GetAbsolutePath(storagePath));
        }
        catch (DirectoryNotFoundException) when (Directory.Exists(_basePath))
        {
        }
    }

    public bool IsAway()
        => !Directory.Exists(_basePath) || !Directory.EnumerateFileSystemEntries(_basePath).Any();

    public string GetAbsolutePath(string storagePath) => Path.Combine(_basePath, storagePath);
}
