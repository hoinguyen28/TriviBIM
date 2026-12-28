using System.Diagnostics;
using Npgsql;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>
/// An advisory lock for triggers: requests stop at a chosen place inside their transaction until <see cref="ReleaseAsync"/>.
/// </summary>
internal sealed class LockWaits : IAsyncDisposable
{
    public const string WaitHere = "PERFORM pg_advisory_xact_lock_shared(419419);";

    private readonly NpgsqlConnection _holder;
    private readonly Database _database;

    private LockWaits(NpgsqlConnection holder, Database database) => (_holder, _database) = (holder, database);

    public static async Task<LockWaits> HoldAsync(string connectionString)
    {
        var holder = new NpgsqlConnection(connectionString);
        await holder.OpenAsync();
        await ExecuteAsync(holder, "SELECT pg_advisory_lock(419419)");
        return new LockWaits(holder, new Database(connectionString));
    }

    /// <summary>False when fewer connections wait: a correct server can let one request in at a time.</summary>
    public async Task<bool> WaitForAsync(int count, TimeSpan limit)
    {
        var time = Stopwatch.StartNew();
        while (time.Elapsed < limit)
        {
            var waiting = await _database.QueryAsync(
                "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'");
            if (int.Parse(waiting[0]) >= count) return true;
            await Task.Delay(20);
        }
        return false;
    }

    public Task ReleaseAsync() => ExecuteAsync(_holder, "SELECT pg_advisory_unlock_all()");

    public async ValueTask DisposeAsync()
    {
        await ReleaseAsync();
        await _holder.DisposeAsync();
    }

    private static async Task ExecuteAsync(NpgsqlConnection connection, string sql)
    {
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
