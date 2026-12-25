using System.Net.Sockets;
using System.Text;
using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A4.RealServer;

/// <summary>An upload over a plain connection that stops in the middle of the file.</summary>
internal sealed class PartialUpload : IDisposable
{
    private readonly TcpClient _connection;

    private PartialUpload(TcpClient connection) => _connection = connection;

    /// <summary>Returns when most of the half has arrived: the buffers between are much smaller than the half.</summary>
    public static async Task<PartialUpload> SendHalfAsync(RealServerFixture server, ModelClient model, int fileSize)
    {
        using var form = UploadBody.Of(IfcText.OfSize(fileSize)).ToHttpContent();
        var body = await form.ReadAsByteArrayAsync();
        var connection = new TcpClient();
        var upload = new PartialUpload(connection);
        await connection.ConnectAsync(server.Address.Host, server.Address.Port);
        var head = $"POST {model.PathOf("/versions")} HTTP/1.1\r\nHost: {server.Address.Authority}\r\nAuthorization: Bearer {server.Token}\r\n"
            + $"X-CSRF: 1\r\nContent-Type: {form.Headers.ContentType}\r\nContent-Length: {body.Length}\r\n\r\n";
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        await connection.GetStream().WriteAsync(Encoding.ASCII.GetBytes(head), limit.Token);
        await connection.GetStream().WriteAsync(body.AsMemory(0, body.Length / 2), limit.Token);
        return upload;
    }

    /// <summary>Ends the connection with a reset, as after a crash, instead of the usual closing.</summary>
    public void Reset()
    {
        _connection.LingerState = new LingerOption(true, 0);
        _connection.Close();
    }

    public void Dispose() => _connection.Dispose();
}
