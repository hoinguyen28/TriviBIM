using System.Diagnostics;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Support;
using Npgsql;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>
/// Stops the server at a chosen place in the middle of a reading, so that a test can kill it or look at it there. The
/// contract has no address for that, so triggers in the database do it. They are put on the tables in which the content
/// of a sample version is found, whatever these are called. The state is kept in sequences: they keep their values when
/// a transaction is rolled back or its connection is lost, and every transaction sees the present value.
/// </summary>
internal sealed class ReadingGate
{
    private const int Open = 1;
    private const int Closed = 2;

    /// <summary>The message of the database at a mark of the kind <see cref="MarkKind.Fail"/>.</summary>
    public const string DatabaseText = "a5 refused by the database";

    private const string Function =
        $$"""
        CREATE SEQUENCE a5_gate;
        CREATE SEQUENCE a5_order;
        CREATE FUNCTION a5_pass() RETURNS trigger LANGUAGE plpgsql AS $$
        DECLARE mark text := substring(to_jsonb(NEW)::text from '{{ReadingMark.Prefix}}[0-9a-f]{32}(?:stop|pass|fail)');
        BEGIN
          IF mark IS NOT NULL THEN
            PERFORM setval(left(mark, 38) || '_order', nextval('a5_order'));
            PERFORM nextval(left(mark, 38) || '_count');
            IF right(mark, 4) = 'stop' THEN
              WHILE (SELECT last_value FROM a5_gate) = 2 LOOP PERFORM pg_sleep(0.02); END LOOP;
            END IF;
            IF right(mark, 4) = 'fail' AND (SELECT last_value FROM a5_gate) = 2 THEN
              RAISE EXCEPTION '{{DatabaseText}}' USING ERRCODE = '22001';
            END IF;
          END IF;
          RETURN NEW;
        END $$;
        """;

    // The state is there from the first statement of the trigger on; a connection that waits in it is a reading that has stopped.
    private const string Stopped = "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event = 'PgSleep'";
    private const string Working =
        """
        SELECT count(*) FROM pg_stat_activity
        WHERE datname = current_database() AND backend_type = 'client backend' AND state <> 'idle' AND pid <> pg_backend_pid()
        """;

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    private readonly Database _database;
    private readonly IReadOnlyList<string> _tables;

    private ReadingGate(Database database, IReadOnlyList<string> tables) => (_database, _tables) = (database, tables);

    /// <summary>Reads a sample version in the model to find the tables. The gate is open.</summary>
    public static async Task<ReadingGate> CreateAsync(TestApp app, ModelClient model)
    {
        var (globalId, value) = (IfcFile.NewGlobalId(), IfcFile.NewGlobalId());
        var file = new IfcFile();
        file.Set(file.Element(globalId), "Set", file.Property("Name", $"IFCLABEL('{value}')"));
        await model.UploadAndReadAsync(file.Body);
        var tables = (await HeldWrites.TablesWithAsync(app, globalId)).Union(await HeldWrites.TablesWithAsync(app, value)).ToList();

        var database = new Database(app.ConnectionString);
        await database.QueryAsync(Function);
        foreach (var table in tables)
            await database.QueryAsync($"CREATE TRIGGER a5_pass BEFORE INSERT ON {table} FOR EACH ROW EXECUTE FUNCTION a5_pass()");
        return new ReadingGate(database, tables);
    }

    public async Task<ReadingMark> NewMarkAsync(MarkKind kind = MarkKind.Pass)
    {
        var key = ReadingMark.Prefix + Guid.NewGuid().ToString("N");
        await _database.QueryAsync($"CREATE SEQUENCE {key}_order; CREATE SEQUENCE {key}_count;");
        return new ReadingMark(key, kind);
    }

    public Task CloseAsync() => _database.QueryAsync($"SELECT setval('a5_gate', {Closed})");

    public Task OpenAsync() => _database.QueryAsync($"SELECT setval('a5_gate', {Open})");

    public Task WaitUntilStoppedAsync(TimeSpan? limit = null) =>
        WaitAsync(async () => await CountAsync(Stopped) > 0, "the server should be reading the version", limit);

    /// <summary>
    /// After a kill: the database ends what the server had asked for and sees then that it is gone. Without this the
    /// next server would meet a transaction that lives only because of the gate. The gate is open afterwards.
    /// </summary>
    public async Task LetDatabaseFinishAsync()
    {
        await OpenAsync();
        await WaitAsync(async () => await CountAsync(Working) == 0, "setup: the database should end the work of the killed server");
    }

    /// <summary>How often the server came to the mark, also in readings that did not end.</summary>
    public async Task<int> CountAsync(ReadingMark mark) =>
        await CountAsync($"SELECT CASE WHEN is_called THEN last_value ELSE 0 END FROM {mark.Key}_count");

    /// <summary>The marks in the order in which the server came to them for the last time.</summary>
    public async Task<List<ReadingMark>> SortAsync(IEnumerable<ReadingMark> marks)
    {
        var numbered = new List<(int Number, ReadingMark Mark)>();
        foreach (var mark in marks)
            numbered.Add((await CountAsync($"SELECT last_value FROM {mark.Key}_order"), mark));
        return numbered.OrderBy(n => n.Number).Select(n => n.Mark).ToList();
    }

    public Task WaitForAsync(ReadingMark mark) => WaitAsync(async () => await CountAsync(mark) > 0, "the server should read the version");

    /// <summary>The rows with the text that other connections can see at this moment.</summary>
    public async Task<List<string>> VisibleRowsAsync(string text)
    {
        var rows = new List<string>();
        foreach (var table in _tables)
            rows.AddRange(await _database.QueryAsync($"SELECT to_jsonb(t)::text FROM {table} t WHERE to_jsonb(t)::text LIKE '%{text}%'"));
        return rows;
    }

    private async Task<int> CountAsync(string sql) => int.Parse((await _database.QueryAsync(sql)).Single());

    private static async Task WaitAsync(Func<Task<bool>> isDone, string purpose, TimeSpan? limit = null)
    {
        var time = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                if (await isDone()) return;
            }
            catch (NpgsqlException) when (limit is not null)
            {
                // The caller has made an outage; the database may still be on its way back.
            }
            if (time.Elapsed > (limit ?? Limit)) throw new XunitException($"This did not happen in time: {purpose}.");
            await Task.Delay(20);
        }
    }
}
