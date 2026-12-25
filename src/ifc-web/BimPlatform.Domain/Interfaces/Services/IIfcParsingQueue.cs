namespace BimPlatform.Domain.Interfaces.Services;

public interface IIfcParsingQueue
{
    ValueTask EnqueueAsync(Guid ifcFileId, CancellationToken ct = default);
    IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken ct);
}
