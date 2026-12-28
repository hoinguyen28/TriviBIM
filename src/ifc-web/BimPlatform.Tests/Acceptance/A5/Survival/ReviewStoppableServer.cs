using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>
/// The server in its own process that can be stopped in the normal way. A process without a window still has a console,
/// and a helper process can join that to send Ctrl+Break, on which .NET stops the server as on SIGTERM.
/// </summary>
internal sealed class ReviewStoppableServer : IAsyncDisposable
{
    private const string SendBreak =
        """
        $k = Add-Type -PassThru -Name Console -Namespace Native -MemberDefinition '
          [DllImport("kernel32.dll")] public static extern bool FreeConsole();
          [DllImport("kernel32.dll")] public static extern bool AttachConsole(uint id);
          [DllImport("kernel32.dll")] public static extern bool GenerateConsoleCtrlEvent(uint kind, uint group);'
        [void]$k::FreeConsole(); [void]$k::AttachConsole(PID); [void]$k::GenerateConsoleCtrlEvent(1, 0); Start-Sleep 1
        """;

    private readonly Process _process;

    private ReviewStoppableServer(TestApp app)
    {
        using (var listener = new TcpListener(IPAddress.Loopback, 0))
        {
            listener.Start();
            Address = new Uri($"http://127.0.0.1:{((IPEndPoint)listener.LocalEndpoint).Port}");
        }
        var start = NewStart("dotnet", Path.Combine(AppContext.BaseDirectory, "BimPlatform.API.dll"));
        start.WorkingDirectory = AppContext.BaseDirectory;
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["ASPNETCORE_URLS"] = Address.ToString();
        foreach (var (key, value) in app.Settings) start.Environment[key.Replace(":", "__")] = value;
        _process = Process.Start(start)!;
    }

    public Uri Address { get; }

    public static async Task<ReviewStoppableServer> StartAsync(TestApp app)
    {
        var server = new ReviewStoppableServer(app);
        using var client = new HttpClient { BaseAddress = server.Address };
        for (var time = Stopwatch.StartNew(); time.Elapsed < TimeSpan.FromSeconds(40); await Task.Delay(50))
        {
            try
            {
                using var health = await client.GetAsync("/health");
                if (health.IsSuccessStatusCode) return server;
            }
            catch (HttpRequestException)
            {
            }
        }
        await server.DisposeAsync();
        throw new TimeoutException("Setup: the server did not start.");
    }

    /// <summary>Asks the server to stop and waits until it has ended by itself. By default .NET gives it 30 seconds.</summary>
    public async Task StopAsync()
    {
        using var helper = Process.Start(NewStart("powershell", "-NoProfile", "-Command", SendBreak.Replace("PID", _process.Id.ToString())))!;
        await _process.WaitForExitAsync(new CancellationTokenSource(TimeSpan.FromSeconds(60)).Token);
        await helper.WaitForExitAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (!_process.HasExited) _process.Kill(entireProcessTree: true);
        await _process.WaitForExitAsync();
        _process.Dispose();
    }

    private static ProcessStartInfo NewStart(string program, params string[] arguments) =>
        new(program, arguments) { UseShellExecute = false, CreateNoWindow = true };
}
