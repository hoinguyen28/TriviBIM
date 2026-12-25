using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Npgsql;
using Testcontainers.PostgreSql;

namespace BimPlatform.Tests.Support;

/// <summary>
/// One PostgreSQL server per test run. Uses BIMPLATFORM_TEST_PG when set, then a private throwaway cluster
/// from a local PostgreSQL install, then Docker. It never touches an installed PostgreSQL service.
/// </summary>
public static class PostgresServer
{
    private const string ClusterPrefix = "bimplatform-test-pg-";

    private static readonly Lazy<Task<string>> AdminConnection = new(StartAsync);

    public static async Task<string> CreateDatabaseAsync()
    {
        var admin = await AdminConnection.Value;
        var name = "t_" + Guid.NewGuid().ToString("N");
        await using var connection = new NpgsqlConnection(admin);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"CREATE DATABASE {name}", connection);
        await command.ExecuteNonQueryAsync();
        return new NpgsqlConnectionStringBuilder(admin) { Database = name, MaxPoolSize = 20 }.ConnectionString;
    }

    public static async Task DropDatabaseAsync(string connectionString)
    {
        var name = new NpgsqlConnectionStringBuilder(connectionString).Database;
        NpgsqlConnection.ClearPool(new NpgsqlConnection(connectionString));
        await using var connection = new NpgsqlConnection(await AdminConnection.Value);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand($"DROP DATABASE IF EXISTS {name} WITH (FORCE)", connection);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<string> StartAsync()
    {
        if (Environment.GetEnvironmentVariable("BIMPLATFORM_TEST_PG") is { Length: > 0 } configured)
            return configured;
        if (FindLocalBinaries() is { } bin)
            return StartLocalCluster(bin);

        var container = new PostgreSqlBuilder("postgres:18-alpine").Build();
        await container.StartAsync();
        return container.GetConnectionString();
    }

    private static string? FindLocalBinaries()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "PostgreSQL");
        return !OperatingSystem.IsWindows() || !Directory.Exists(root)
            ? null
            : Directory.GetDirectories(root)
                .OrderByDescending(d => int.TryParse(Path.GetFileName(d), out var v) ? v : 0)
                .Select(d => Path.Combine(d, "bin"))
                .FirstOrDefault(b => File.Exists(Path.Combine(b, "initdb.exe")));
    }

    private static string StartLocalCluster(string bin)
    {
        DeleteAbandonedClusters(bin);
        var root = Path.Combine(Path.GetTempPath(), ClusterPrefix + Guid.NewGuid().ToString("N"));
        var data = Path.Combine(root, "data");
        Directory.CreateDirectory(root);
        File.WriteAllText(Path.Combine(root, "owner"), OwnerId(Process.GetCurrentProcess()));

        Run(Path.Combine(bin, "initdb.exe"), "-D", data, "-U", "postgres", "-A", "trust", "-E", "UTF8", "--locale=C", "--no-sync");

        var port = FreePort();
        AppDomain.CurrentDomain.ProcessExit += (_, _) =>
        {
            try
            {
                Run(Path.Combine(bin, "pg_ctl.exe"), "-D", data, "-m", "immediate", "-w", "stop");
                Directory.Delete(root, recursive: true);
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Test PostgreSQL cleanup failed for {root}: {ex.Message}");
            }
        };
        Run(Path.Combine(bin, "pg_ctl.exe"), "-D", data, "-l", Path.Combine(root, "server.log"), "-w",
            "-o", $"-p {port} -c listen_addresses=127.0.0.1 -c fsync=off -c shared_buffers=32MB -c max_connections=200", "start");
        return $"Host=127.0.0.1;Port={port};Username=postgres;Database=postgres";
    }

    // A killed test host cannot clean up, so each run stops and deletes the clusters whose owner is gone.
    private static void DeleteAbandonedClusters(string bin)
    {
        foreach (var root in Directory.GetDirectories(Path.GetTempPath(), ClusterPrefix + "*"))
        {
            try
            {
                if (OwnerIsRunning(root)) continue;
                var data = Path.Combine(root, "data");
                if (File.Exists(Path.Combine(data, "postmaster.pid")))
                    Run(Path.Combine(bin, "pg_ctl.exe"), "-D", data, "-m", "immediate", "-w", "stop");
                Directory.Delete(root, recursive: true);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException)
            {
                Console.Error.WriteLine($"Could not remove the old test cluster {root}: {ex.Message}");
            }
        }
    }

    private static string OwnerId(Process process) => $"{process.Id}:{process.StartTime.ToUniversalTime().Ticks}";

    private static bool OwnerIsRunning(string root)
    {
        var file = Path.Combine(root, "owner");
        if (!File.Exists(file)) return Directory.GetCreationTimeUtc(root) > DateTime.UtcNow.AddMinutes(-2);
        var owner = File.ReadAllText(file);
        try
        {
            using var process = Process.GetProcessById(int.Parse(owner.Split(':')[0]));
            return OwnerId(process) == owner;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static void Run(string file, params string[] arguments)
    {
        // Output is not redirected: the server started by pg_ctl would inherit the pipes and keep them open.
        var start = new ProcessStartInfo(file) { UseShellExecute = false, CreateNoWindow = true };
        foreach (var argument in arguments)
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start)!;
        if (!process.WaitForExit(60_000) || process.ExitCode != 0)
            throw new InvalidOperationException($"{Path.GetFileName(file)} failed.");
    }
}
