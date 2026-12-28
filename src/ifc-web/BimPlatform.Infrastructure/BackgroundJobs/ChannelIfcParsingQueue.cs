using System.Threading.Channels;

namespace BimPlatform.Infrastructure.BackgroundJobs;

public class ChannelIfcParsingQueue
{
    // Unbounded: it holds only ids, and an upload must not wait for the files in front of it.
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    public void Enqueue(Guid versionId) => _channel.Writer.TryWrite(versionId);

    public IAsyncEnumerable<Guid> DequeueAllAsync(CancellationToken ct) => _channel.Reader.ReadAllAsync(ct);
}
