using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using BimPlatform.Tests.Support;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

/// <summary>Behaviour that only the real web server has; the in-memory test server has no request size limit.</summary>
public sealed class ReviewRealServerTests
{
    [Fact, Trait("Rule", "A2.8")]
    public async Task Sign_in_body_over_the_size_limit_is_a_client_error()
    {
        await using var app = await TestApp.CreateAsync();
        var address = $"http://127.0.0.1:{FreePort()}";
        using var process = Start(app, address);
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(address) };
            await WaitUntilHealthyAsync(client, process);
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/login")
            {
                Content = new StringContent($$"""{"username":"somebody","password":"{{new string('x', 31_000_000)}}"}""", Encoding.UTF8, "application/json"),
            };
            request.Headers.Add("X-CSRF", "1");
            // The server may answer before it has read the body, so the client asks first.
            request.Headers.ExpectContinue = true;

            using var response = await client.SendAsync(request);

            ((int)response.StatusCode).Should().BeInRange(400, 499, "the body is over the limit of 30,000,000 bytes: {0}",
                await response.Content.ReadAsStringAsync());
        }
        finally
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
        }
    }

    private static Process Start(TestApp app, string address)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = AppContext.BaseDirectory,
            RedirectStandardOutput = true, RedirectStandardError = true,
        };
        start.ArgumentList.Add(Path.Combine(AppContext.BaseDirectory, "BimPlatform.API.dll"));
        start.Environment["ASPNETCORE_ENVIRONMENT"] = "Production";
        start.Environment["ASPNETCORE_URLS"] = address;
        foreach (var (key, value) in app.Settings)
            start.Environment[key.Replace(":", "__")] = value;
        var process = Process.Start(start)!;
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        return process;
    }

    private static async Task WaitUntilHealthyAsync(HttpClient client, Process process)
    {
        var time = Stopwatch.StartNew();
        while (time.Elapsed < TimeSpan.FromSeconds(40) && !process.HasExited)
        {
            try
            {
                using var health = await client.GetAsync("/health");
                if (health.StatusCode == HttpStatusCode.OK) return;
            }
            catch (HttpRequestException)
            {
            }
            await Task.Delay(200);
        }
        throw new TimeoutException("Setup: the server did not start.");
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
