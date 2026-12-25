using System.Net;

namespace BimPlatform.Tests.Acceptance.A4.Running;

/// <summary>Sends the first half of a request body and the rest only after <see cref="Continue"/>.</summary>
internal sealed class PausedContent : HttpContent
{
    private readonly byte[] _body;
    private readonly TaskCompletionSource _firstHalf = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _continue = new(TaskCreationOptions.RunContinuationsAsynchronously);

    private PausedContent(byte[] body, HttpContent original)
    {
        _body = body;
        foreach (var (name, values) in original.Headers)
            Headers.TryAddWithoutValidation(name, values);
    }

    public Task FirstHalfIsSent => _firstHalf.Task;

    public static async Task<PausedContent> CreateAsync(HttpContent original) => new(await original.ReadAsByteArrayAsync(), original);

    public void Continue() => _continue.TrySetResult();

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        var half = _body.Length / 2;
        await stream.WriteAsync(_body.AsMemory(0, half));
        await stream.FlushAsync();
        _firstHalf.TrySetResult();
        await _continue.Task;
        await stream.WriteAsync(_body.AsMemory(half));
    }

    protected override bool TryComputeLength(out long length)
    {
        length = _body.Length;
        return true;
    }
}
