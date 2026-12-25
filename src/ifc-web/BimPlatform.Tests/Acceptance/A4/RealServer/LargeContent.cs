using System.Net;
using System.Net.Http.Headers;

namespace BimPlatform.Tests.Acceptance.A4.RealServer;

/// <summary>A valid IFC file that is made while it is sent, so that its size needs no memory.</summary>
internal sealed class LargeContent : HttpContent
{
    private readonly long _size;
    private readonly byte[] _start;
    private readonly byte[] _end;

    public LargeContent(long size)
    {
        _size = size;
        (_start, _end) = IfcText.Halves();
        Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
    }

    protected override async Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        var spaces = new byte[1024 * 1024];
        spaces.AsSpan().Fill((byte)' ');
        await stream.WriteAsync(_start);
        for (var left = _size - _start.Length - _end.Length; left > 0; left -= spaces.Length)
            await stream.WriteAsync(spaces.AsMemory(0, (int)Math.Min(left, spaces.Length)));
        await stream.WriteAsync(_end);
    }

    protected override bool TryComputeLength(out long length)
    {
        length = _size;
        return true;
    }
}
