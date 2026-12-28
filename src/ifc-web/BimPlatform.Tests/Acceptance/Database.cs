using Npgsql;

namespace BimPlatform.Tests.Acceptance;

/// <summary>Direct access to one test database, for checks and for simulated outages.</summary>
internal sealed class Database(string connectionString)
{
    private readonly string _direct = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false }.ConnectionString;
    private readonly string _maintenance =
        new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false, Database = "postgres" }.ConnectionString;
    private readonly string _name = new NpgsqlConnectionStringBuilder(connectionString).Database!;

    public Task<List<string>> QueryAsync(string sql) => QueryAsync(_direct, sql);

    /// <summary>Tables of the application, as quoted names with their object id, which changes when a table is recreated.</summary>
    public Task<List<string>> ApplicationTablesAsync() => QueryAsync(
        """
        SELECT format('%I.%I', n.nspname, c.relname) || ' ' || c.oid
        FROM pg_class c JOIN pg_namespace n ON n.oid = c.relnamespace
        WHERE c.relkind IN ('r', 'p') AND n.nspname NOT IN ('pg_catalog', 'information_schema', 'pg_toast')
          AND c.relname <> '__EFMigrationsHistory'
        ORDER BY 1
        """);

    public Task<List<string>> ColumnsAsync() => QueryAsync(
        """
        SELECT concat_ws('|', table_schema, table_name, column_name, data_type, is_nullable, column_default)
        FROM information_schema.columns
        WHERE table_schema NOT IN ('pg_catalog', 'information_schema')
        ORDER BY 1
        """);

    public Task<List<string>> MigrationHistoryAsync() =>
        QueryAsync("""SELECT concat_ws('|', "MigrationId", "ProductVersion", xmin) FROM "__EFMigrationsHistory" ORDER BY 1""");

    public async Task BlockConnectionsAsync()
    {
        await QueryAsync(_maintenance, $"ALTER DATABASE {_name} WITH ALLOW_CONNECTIONS false");
        var deadline = DateTime.UtcNow.AddSeconds(10);
        while (await EndConnectionsAsync() > 0)
        {
            if (DateTime.UtcNow > deadline)
                throw new TimeoutException("The test could not close the database connections.");
            await Task.Delay(20);
        }
    }

    /// <summary>Ends all connections, as a restart of the database does, but takes new ones at once. Returns their number.</summary>
    public async Task<int> EndConnectionsAsync() => (await QueryAsync(_maintenance,
        $"SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = '{_name}' AND backend_type = 'client backend'")).Count;

    public Task AllowConnectionsAsync() => QueryAsync(_maintenance, $"ALTER DATABASE {_name} WITH ALLOW_CONNECTIONS true");

    private static async Task<List<string>> QueryAsync(string connectionString, string sql)
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<string>();
        while (await reader.ReadAsync())
            rows.Add(reader.GetValue(0).ToString() ?? "");
        return rows;
    }
}
