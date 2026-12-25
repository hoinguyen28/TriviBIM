using System.Net;
using System.Text.Json;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Npgsql;

namespace BimPlatform.Tests.Acceptance.A1;

public class HealthTests
{
    private static readonly TimeSpan RecoveryLimit = TimeSpan.FromSeconds(15);

    [Fact, Trait("Rule", "A1.6")]
    public async Task A1_6_Health_is_public_and_healthy_while_the_database_answers()
    {
        await using var app = await TestApp.StartAsync();
        using var client = app.CreateClient();

        await ExpectHealthAsync(client, HttpStatusCode.OK, "Healthy");
    }

    [Fact, Trait("Rule", "A1.7")]
    public async Task A1_7_Health_is_unhealthy_without_details_while_the_database_refuses_connections()
    {
        await using var app = await TestApp.StartAsync();
        using var client = app.CreateClient();
        await ExpectHealthAsync(client, HttpStatusCode.OK, "Healthy");

        await new Database(app.ConnectionString).BlockConnectionsAsync();

        // The first request can hit a dead pooled connection and the next ones a refused new connection.
        for (var i = 0; i < 3; i++)
            await ExpectHealthAsync(client, HttpStatusCode.ServiceUnavailable, "Unhealthy");
    }

    [Fact, Trait("Rule", "A1.8")]
    public async Task A1_8_Health_recovers_without_a_restart_every_time_the_database_returns()
    {
        await using var app = await TestApp.StartAsync();
        using var client = app.CreateClient();
        var database = new Database(app.ConnectionString);

        for (var outage = 0; outage < 2; outage++)
        {
            await database.BlockConnectionsAsync();
            await ExpectHealthAsync(client, HttpStatusCode.ServiceUnavailable, "Unhealthy");

            await database.AllowConnectionsAsync();
            await WaitUntilHealthyAsync(client);
        }
    }

    [Fact, Trait("Rule", "A1.7"), Trait("Rule", "A1.8")]
    public async Task A1_7_and_8_Frozen_database_host_is_unhealthy_and_recovers()
    {
        var direct = await PostgresServer.CreateDatabaseAsync();
        try
        {
            var target = new NpgsqlConnectionStringBuilder(direct);
            await using var proxy = new StallingProxy(target.Host!, target.Port);
            var proxied = new NpgsqlConnectionStringBuilder(direct)
            {
                Host = "127.0.0.1",
                Port = proxy.Port,
                Timeout = 2,
                CommandTimeout = 2,
            };
            await using var app = await TestApp.StartAsync(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = proxied.ConnectionString,
            });
            using var client = app.CreateClient();
            client.Timeout = TimeSpan.FromSeconds(25);
            await ExpectHealthAsync(client, HttpStatusCode.OK, "Healthy");

            proxy.Stall();
            await ExpectHealthAsync(client, HttpStatusCode.ServiceUnavailable, "Unhealthy");

            proxy.Resume();
            await WaitUntilHealthyAsync(client);
        }
        finally
        {
            await PostgresServer.DropDatabaseAsync(direct);
        }
    }

    private static async Task WaitUntilHealthyAsync(HttpClient client)
    {
        var deadline = DateTime.UtcNow + RecoveryLimit;
        while (DateTime.UtcNow < deadline)
        {
            using var response = await client.GetAsync("/health");
            if (response.StatusCode == HttpStatusCode.OK) break;
            await Task.Delay(100);
        }
        await ExpectHealthAsync(client, HttpStatusCode.OK, "Healthy");
    }

    private static async Task ExpectHealthAsync(HttpClient client, HttpStatusCode code, string status)
    {
        using var response = await client.GetAsync("/health");
        var body = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(code, "the body was: {0}", body);
        response.Content.Headers.ContentType?.MediaType.Should().Be("application/json");
        using var json = JsonDocument.Parse(body);
        json.RootElement.EnumerateObject().Select(p => $"{p.Name}={p.Value}").Should().Equal($"status={status}");
    }
}
