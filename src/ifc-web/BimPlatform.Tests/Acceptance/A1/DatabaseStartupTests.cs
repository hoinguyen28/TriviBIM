using System.Net;
using System.Net.Sockets;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace BimPlatform.Tests.Acceptance.A1;

public class DatabaseStartupTests
{
    [Theory, Trait("Rule", "A1.3")]
    [InlineData("Production")]
    [InlineData("Development")]
    [InlineData("Staging")]
    public async Task A1_3_Empty_database_gets_the_schema_and_migration_history(string environment)
    {
        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?> { ["environment"] = environment });
        var database = new Database(app.ConnectionString);
        (await database.ApplicationTablesAsync()).Should().BeEmpty("the test must begin with an empty database");

        app.Start();

        app.Services.GetRequiredService<IHostEnvironment>().EnvironmentName.Should().Be(environment);
        (await database.ApplicationTablesAsync()).Should().NotBeEmpty();
        (await database.QueryAsync("SELECT to_regclass('public.\"__EFMigrationsHistory\"')::text"))
            .Should().Equal(["\"__EFMigrationsHistory\""], "the schema must come from EF Core migrations");
        (await database.MigrationHistoryAsync()).Should().NotBeEmpty();
    }

    [Fact, Trait("Rule", "A1.4")]
    public async Task A1_4_Second_start_applies_nothing_again()
    {
        await using var app = await TestApp.StartAsync();
        var database = new Database(app.ConnectionString);
        var history = await database.MigrationHistoryAsync();
        var tables = await database.ApplicationTablesAsync();
        var columns = await database.ColumnsAsync();
        history.Should().NotBeEmpty();

        await app.RestartAsync();

        (await database.MigrationHistoryAsync()).Should().Equal(history);
        (await database.ApplicationTablesAsync()).Should().Equal(tables);
        (await database.ColumnsAsync()).Should().Equal(columns);
        using var client = app.CreateClient();
        (await client.GetAsync("/health")).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact, Trait("Rule", "A1.4")]
    public async Task A1_4_Second_start_keeps_existing_data()
    {
        var server = new ProjectServer();
        await server.InitializeAsync();
        try
        {
            var house = await server.HouseAsync();
            var viewer = (await server.CastAsync()).Viewer;
            var answers = await ReadEverythingAsync(server, viewer, house);
            // The file is read and nothing was deleted, so no work is left and every row is data.
            var rows = await SecretScan.DumpAsync(server.App.ConnectionString);

            await server.App.RestartAsync();

            // Before the first request: a request may change the rows of a sign-in.
            var lost = rows.Except(await SecretScan.DumpAsync(server.App.ConnectionString)).ToList();
            lost.Should().BeEmpty("the second start keeps every row");
            (await ReadEverythingAsync(server, viewer, house)).Should().Equal(answers);
        }
        finally
        {
            await server.DisposeAsync();
        }
    }

    [Fact, Trait("Rule", "A1.5")]
    public async Task A1_5_Closed_database_port_stops_startup()
    {
        // Proves that the refusal below comes from the database and not from another setting.
        await using (await TestApp.StartAsync()) { }

        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] =
                $"Host=127.0.0.1;Port={ClosedPort()};Username=postgres;Password=x;Database=none;Timeout=3",
        });

        await StartupProbe.ExpectStartupErrorAsync(app);
    }

    [Fact, Trait("Rule", "A1.5")]
    public async Task A1_5_Database_that_refuses_connections_stops_startup_until_it_accepts_them()
    {
        await using var app = await TestApp.CreateAsync();
        var database = new Database(app.ConnectionString);
        await database.BlockConnectionsAsync();

        await StartupProbe.ExpectStartupErrorAsync(app);

        await database.AllowConnectionsAsync();
        app.Start();
        (await database.MigrationHistoryAsync()).Should().NotBeEmpty();
    }

    /// <summary>The answer to every read request about the project, with the file itself, after a new sign-in.</summary>
    private static async Task<List<string>> ReadEverythingAsync(ProjectServer server, Account account, ProjectIds ids)
    {
        using var caller = await server.Accounts.SignInAsync(account);
        var answers = new List<string>();
        foreach (var row in AccessMatrix.Rows.Where(r => r.Method == "GET"))
            answers.Add($"{row.Path} {(await caller.GetAsync(ids.Fill(row.Path))).Expect(HttpStatusCode.OK, "read").Body}");
        return answers;
    }

    private static int ClosedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
