using BimPlatform.Domain.Interfaces.Services;
using System.Runtime.CompilerServices;
using System.Threading.Channels;

namespace BimPlatform.Infrastructure.BackgroundJobs;

public class ChannelIfcParsingQueue : IIfcParsingQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateBounded<Guid>(
        new BoundedChannelOptions(100)
        {
            FullMode = BoundedChannelFullMode.Wait,
            SingleReader = true
        });

    public async ValueTask EnqueueAsync(Guid ifcFileId, CancellationToken ct = default)
        => await _channel.Writer.WriteAsync(ifcFileId, ct);

    public async IAsyncEnumerable<Guid> DequeueAllAsync([EnumeratorCancellation] CancellationToken ct)
    {
        await foreach (var id in _channel.Reader.ReadAllAsync(ct))
            yield return id;
    }
}
