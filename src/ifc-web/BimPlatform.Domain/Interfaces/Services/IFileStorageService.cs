namespace BimPlatform.Domain.Interfaces.Services;

public interface IFileStorageService
{
    Task<string> SaveAsync(Stream fileStream, string fileName, string containerPath, CancellationToken ct = default);
    Task<Stream> GetAsync(string storagePath, CancellationToken ct = default);
    Task DeleteAsync(string storagePath, CancellationToken ct = default);
    Task DeleteContainerAsync(string containerPath, CancellationToken ct = default);
    Task<bool> ExistsAsync(string storagePath, CancellationToken ct = default);
    string GetAbsolutePath(string storagePath);
}
