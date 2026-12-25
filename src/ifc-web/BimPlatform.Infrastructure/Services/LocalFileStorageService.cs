using BimPlatform.Domain.Interfaces.Services;
using Microsoft.Extensions.Configuration;

namespace BimPlatform.Infrastructure.Services;

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _basePath;

    public LocalFileStorageService(IConfiguration config)
    {
        _basePath = config["Storage:BasePath"]
            ?? Path.Combine(AppContext.BaseDirectory, "storage");
        Directory.CreateDirectory(_basePath);
    }

    public async Task<string> SaveAsync(Stream fileStream, string fileName, string containerPath, CancellationToken ct = default)
    {
        var directory = Path.Combine(_basePath, containerPath);
        Directory.CreateDirectory(directory);

        var uniqueName = $"{Guid.NewGuid()}{Path.GetExtension(fileName)}";
        var fullPath = Path.Combine(directory, uniqueName);

        await using var fs = File.Create(fullPath);
        await fileStream.CopyToAsync(fs, ct);

        return Path.GetRelativePath(_basePath, fullPath).Replace('\\', '/');
    }

    public Task<Stream> GetAsync(string storagePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, storagePath);
        // On Windows an open download would otherwise block the deletion of the file.
        Stream stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read,
            FileShare.Read | FileShare.Delete, bufferSize: 81920, useAsync: true);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(string storagePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, storagePath);
        if (File.Exists(fullPath))
            File.Delete(fullPath);
        return Task.CompletedTask;
    }

    public Task DeleteContainerAsync(string containerPath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, containerPath);
        if (Directory.Exists(fullPath))
            Directory.Delete(fullPath, recursive: true);
        return Task.CompletedTask;
    }

    public Task<bool> ExistsAsync(string storagePath, CancellationToken ct = default)
    {
        var fullPath = Path.Combine(_basePath, storagePath);
        return Task.FromResult(File.Exists(fullPath));
    }

    public string GetAbsolutePath(string storagePath)
        => Path.Combine(_basePath, storagePath);
}
