using System.Net;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;

namespace BimPlatform.Tests.Acceptance.A1;

public class ReviewTests
{
    private const string ConnectionKey = "ConnectionStrings:DefaultConnection";
    private const string StorageKey = "Storage:BasePath";

    [Fact, Trait("Rule", "A1.1"), Trait("Rule", "A1.2")]
    public void Settings_nobody_configured_are_reported_as_missing()
    {
        // The connection is missing as well, so the server stops before it creates any folder.
        using var factory = new UnconfiguredFactory();

        var error = Record.Exception(() => _ = factory.Server);

        error.Should().NotBeNull();
        StartupProbe.Chain(error!).Select(e => e.Message)
            .Should().Contain(m => m.Contains(ConnectionKey) && m.Contains(StorageKey));
    }

    [Fact, Trait("Rule", "A1.6")]
    public async Task Parallel_health_requests_do_not_use_up_the_database_connections()
    {
        const int connectionLimit = 10;
        var admin = await PostgresServer.CreateDatabaseAsync();
        var role = "r_" + Guid.NewGuid().ToString("N");
        var name = new NpgsqlConnectionStringBuilder(admin).Database;
        var direct = new Database(admin);
        try
        {
            await direct.QueryAsync($"CREATE ROLE {role} LOGIN PASSWORD 'review' CONNECTION LIMIT {connectionLimit}");
            await direct.QueryAsync($"ALTER DATABASE {name} OWNER TO {role}");
            var limited = new NpgsqlConnectionStringBuilder(admin) { Username = role, Password = "review", MaxPoolSize = 5 };
            await using var app = await TestApp.StartAsync(new Dictionary<string, string?> { [ConnectionKey] = limited.ConnectionString });
            using var client = app.CreateClient();

            var codes = await Task.WhenAll(Enumerable.Range(0, 60).Select(async _ =>
            {
                using var response = await client.GetAsync("/health");
                return response.StatusCode;
            }));

            codes.Should().OnlyContain(code => code == HttpStatusCode.OK);
        }
        finally
        {
            await PostgresServer.DropDatabaseAsync(admin);
            await DropRoleAsync(role);
        }
    }

    [Fact, Trait("Rule", "A1.6")]
    public async Task Health_is_healthy_with_a_multiplexing_connection_string()
    {
        var database = await PostgresServer.CreateDatabaseAsync();
        try
        {
            await using var app = await TestApp.StartAsync(new Dictionary<string, string?>
            {
                [ConnectionKey] = new NpgsqlConnectionStringBuilder(database) { Multiplexing = true }.ConnectionString,
            });
            using var client = app.CreateClient();

            using var response = await client.GetAsync("/health");

            response.StatusCode.Should().Be(HttpStatusCode.OK, "the server itself started and works with this database");
        }
        finally
        {
            await PostgresServer.DropDatabaseAsync(database);
        }
    }

    [Fact, Trait("Rule", "A1.6")]
    public async Task Health_over_http_answers_when_an_https_port_is_configured()
    {
        await using var app = await TestApp.StartAsync(new Dictionary<string, string?> { ["https_port"] = "443" });
        using var client = app.CreateClient();
        using var response = await client.GetAsync("http://localhost/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Viewer_files_are_served_and_not_replaced_by_the_viewer_page()
    {
        var root = Path.Combine(Path.GetTempPath(), "bimplatform-review-web-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(root, "viewer", "assets"));
        try
        {
            await File.WriteAllTextAsync(Path.Combine(root, "viewer", "index.html"), "<!doctype html><title>page</title>");
            await File.WriteAllTextAsync(Path.Combine(root, "viewer", "assets", "app.js"), "export const marker = 1;");
            await using var app = await TestApp.StartAsync(new Dictionary<string, string?> { ["webroot"] = root });
            using var client = app.CreateClient();

            (await client.GetStringAsync("/viewer/assets/app.js")).Should().Be("export const marker = 1;");
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private static async Task DropRoleAsync(string role)
    {
        var other = await PostgresServer.CreateDatabaseAsync();
        try
        {
            await new Database(other).QueryAsync($"DROP ROLE IF EXISTS {role}");
        }
        finally
        {
            await PostgresServer.DropDatabaseAsync(other);
        }
    }

    private sealed class UnconfiguredFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder) => builder.UseEnvironment("Production");
    }
}
