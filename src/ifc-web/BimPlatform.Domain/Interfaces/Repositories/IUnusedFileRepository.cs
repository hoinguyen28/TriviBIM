namespace BimPlatform.Domain.Interfaces.Repositories;

/// <inheritdoc cref="Entities.UnusedFile"/>
public interface IUnusedFileRepository
{
    Task ReserveAsync(string storagePath, CancellationToken ct = default);

    /// <summary>Lets the file be deleted. Does nothing when a version uses it by now.</summary>
    Task ReleaseAsync(string storagePath);

    /// <summary>Only for the start of the server, when no upload can be running.</summary>
    Task ReleaseAllAsync(CancellationToken ct = default);

    Task<IReadOnlyList<string>> GetReleasedAsync(CancellationToken ct = default);

    /// <summary>The file does not exist any more.</summary>
    Task RemoveAsync(string storagePath, CancellationToken ct = default);
}
