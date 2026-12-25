using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;

namespace BimPlatform.Tests.Acceptance;

/// <summary>TCP proxy that can stop passing data while it keeps connections open, like a frozen database host.</summary>
internal sealed class StallingProxy : IAsyncDisposable
{
    private readonly string _targetHost;
    private readonly int _targetPort;
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly ConcurrentBag<TcpClient> _sockets = [];
    private volatile bool _stalled;

    public StallingProxy(string targetHost, int targetPort)
    {
        (_targetHost, _targetPort) = (targetHost, targetPort);
        _listener.Start();
        _ = AcceptAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    public void Stall() => _stalled = true;

    public void Resume()
    {
        CloseSockets();
        _stalled = false;
    }

    public ValueTask DisposeAsync()
    {
        _listener.Stop();
        CloseSockets();
        return ValueTask.CompletedTask;
    }

    private async Task AcceptAsync()
    {
        try
        {
            while (true)
                _ = ServeAsync(await _listener.AcceptTcpClientAsync());
        }
        catch (Exception ex) when (ex is SocketException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }

    private async Task ServeAsync(TcpClient client)
    {
        _sockets.Add(client);
        if (_stalled) return;
        var target = new TcpClient();
        _sockets.Add(target);
        try
        {
            await target.ConnectAsync(_targetHost, _targetPort);
            await Task.WhenAny(PumpAsync(client, target), PumpAsync(target, client));
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException)
        {
        }
        if (_stalled) return;
        client.Dispose();
        target.Dispose();
    }

    private async Task PumpAsync(TcpClient from, TcpClient to)
    {
        try
        {
            var buffer = new byte[16 * 1024];
            int read;
            while ((read = await from.GetStream().ReadAsync(buffer)) > 0)
                if (!_stalled)
                    await to.GetStream().WriteAsync(buffer.AsMemory(0, read));
        }
        catch (Exception ex) when (ex is IOException or SocketException or ObjectDisposedException or InvalidOperationException)
        {
        }
    }

    private void CloseSockets()
    {
        while (_sockets.TryTake(out var socket))
            socket.Dispose();
    }
}
