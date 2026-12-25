using System.Diagnostics;
using BimPlatform.Tests.Support;
using Npgsql;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Lets a second request arrive while the first one is at work in the database.</summary>
internal static class MeetingRequests
{
    /// <summary>
    /// The tables can be read but not written until both requests wait, the first one in front. When
    /// <paramref name="secondMustWait"/> is false, the second may also be answered or do other work.
    /// </summary>
    public static async Task<(ApiResponse First, ApiResponse Second)> RunAsync(TestApp app, IEnumerable<string> tables,
        Func<Task<ApiResponse>> first, Func<Task<ApiResponse>> second, bool secondMustWait = true)
    {
        await using var connection = new NpgsqlConnection(app.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using (var hold = new NpgsqlCommand($"LOCK TABLE {string.Join(", ", tables)} IN SHARE MODE", connection, transaction))
            await hold.ExecuteNonQueryAsync();
        var running = first();
        if (!await WaitAsync(app, 1, running, TimeSpan.FromSeconds(5))) throw Missing(1);
        var late = second();
        if (!await WaitAsync(app, 2, late, TimeSpan.FromSeconds(secondMustWait ? 5 : 1)) && secondMustWait) throw Missing(2);
        await transaction.CommitAsync();
        return (await running, await late);
    }

    private static async Task<bool> WaitAsync(TestApp app, int count, Task request, TimeSpan limit)
    {
        var database = new Database(app.ConnectionString);
        var time = Stopwatch.StartNew();
        while (time.Elapsed < limit && !request.IsCompleted)
        {
            var waiting = await database.QueryAsync(
                "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'");
            if (int.Parse(waiting[0]) >= count) return true;
            await Task.Delay(20);
        }
        return false;
    }

    private static TimeoutException Missing(int count) => new($"Setup: {count} requests should wait for the database.");
}
