using System.Net;
using System.Net.Sockets;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Npgsql;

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
        await using var app = await TestApp.StartAsync();
        var database = new Database(app.ConnectionString);
        var inserted = await InsertRowsIntoIndependentTablesAsync(database);
        inserted.Should().NotBeEmpty("the test needs application data that the second start could lose");

        await app.RestartAsync();

        foreach (var (table, row) in inserted)
            (await database.QueryAsync($"SELECT to_jsonb(t)::text FROM {table} t")).Should().Contain(row, "{0} had this row", table);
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

    // The contract names no table, so the rows are built from the catalogue. Tables with foreign keys are left out.
    private static async Task<List<(string Table, string Row)>> InsertRowsIntoIndependentTablesAsync(Database database)
    {
        var tables = await database.QueryAsync(
            """
            SELECT format('%I.%I', n.nspname, c.relname)
            FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
            WHERE c.relkind = 'r' AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'pg_toast')
              AND c.relname <> '__EFMigrationsHistory'
              AND NOT EXISTS (SELECT 1 FROM pg_constraint k WHERE k.conrelid = c.oid AND k.contype = 'f')
            ORDER BY 1
            """);
        var inserted = new List<(string, string)>();
        foreach (var table in tables)
        {
            var columns = await database.QueryAsync(
                $"""
                 SELECT format('%I', attname) || '=' || CASE
                     WHEN typcategory = 'A' THEN '''{"{}"}'''
                     WHEN typname = 'uuid' THEN 'gen_random_uuid()'
                     WHEN typname IN ('json', 'jsonb') THEN '''{"{}"}'''
                     WHEN typname = 'bytea' THEN '''\x01'''
                     WHEN typcategory = 'S' THEN '''a1'''
                     WHEN typcategory = 'N' THEN '1'
                     WHEN typcategory = 'B' THEN 'false'
                     WHEN typcategory = 'D' THEN 'now()'
                     ELSE 'NULL' END
                 FROM pg_attribute JOIN pg_type ON pg_type.oid = atttypid
                 WHERE attrelid = '{table}'::regclass AND attnum > 0 AND NOT attisdropped
                   AND attnotnull AND NOT atthasdef AND attidentity = '' AND attgenerated = ''
                 ORDER BY attnum
                 """);
            var pairs = columns.Select(c => c.Split('=', 2)).ToList();
            var insert = pairs.Count == 0
                ? $"INSERT INTO {table} DEFAULT VALUES"
                : $"INSERT INTO {table} ({string.Join(", ", pairs.Select(p => p[0]))}) VALUES ({string.Join(", ", pairs.Select(p => p[1]))})";
            try
            {
                inserted.Add((table, (await database.QueryAsync($"{insert} RETURNING to_jsonb({table.Split('.', 2)[1]})::text")).Single()));
            }
            catch (PostgresException ex) when (ex.SqlState.StartsWith("23"))
            {
                // Generated values can break a check constraint; the caller requires at least one usable table.
            }
        }
        return inserted;
    }

    private static int ClosedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
