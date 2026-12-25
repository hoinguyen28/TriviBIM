using System.Diagnostics;
using BimPlatform.Tests.Support;
using Npgsql;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance;

/// <summary>
/// Makes races repeatable. While requests start, account rows can be read but not written, so all of them get past
/// a check that takes no lock before any of them writes. Then the writes are released together.
/// </summary>
internal static class HeldWrites
{
    public static async Task<ApiResponse[]> RunAsync(TestApp app, string username, params Func<Task<ApiResponse>>[] requests)
    {
        var tables = await TablesWithAsync(app, username);

        await using var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using (var hold = new NpgsqlCommand($"LOCK TABLE {string.Join(", ", tables)} IN SHARE MODE", connection, transaction))
            await hold.ExecuteNonQueryAsync();

        var running = Task.WhenAll(requests.Select(r => r()));
        await WaitUntilBlockedAsync(app, requests.Length, running);
        await transaction.CommitAsync();
        return await running;
    }

    /// <summary>The tables with a row that holds the value, whatever they are called.</summary>
    public static async Task<List<string>> TablesWithAsync(TestApp app, string value)
    {
        var tables = (await SecretScan.DumpAsync(app.ConnectionString))
            .Where(row => SecretScan.ValuesOf(row).Contains(value, StringComparer.OrdinalIgnoreCase))
            .Select(row => row[..row.IndexOf(" {", StringComparison.Ordinal)]).Distinct().ToList();
        return tables.Count > 0 ? tables : throw new XunitException($"Setup: no table holds '{value}', so its rows cannot be held.");
    }

    // A correct server can let one request in at a time; then fewer connections wait and the time limit ends the wait.
    private static async Task WaitUntilBlockedAsync(TestApp app, int count, Task running)
    {
        var database = new Database(app.ConnectionString);
        var time = Stopwatch.StartNew();
        while (time.Elapsed < TimeSpan.FromSeconds(1.5) && !running.IsCompleted)
        {
            var waiting = await database.QueryAsync(
                "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'");
            if (int.Parse(waiting[0]) >= count) return;
            await Task.Delay(20);
        }
    }
}
