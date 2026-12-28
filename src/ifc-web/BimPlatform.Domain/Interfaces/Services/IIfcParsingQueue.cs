namespace BimPlatform.Domain.Interfaces.Services;

public interface IIfcParsingQueue
{
    void Enqueue(Guid versionId);
    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken ct);
}
