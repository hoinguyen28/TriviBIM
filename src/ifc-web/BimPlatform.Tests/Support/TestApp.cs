using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;

namespace BimPlatform.Tests.Support;

/// <summary>
/// The real API on a real PostgreSQL database and a temporary storage folder, both removed on dispose.
/// Runs as Production. Use <see cref="RestartAsync"/> to stop the server and start it again on the same data.
/// </summary>
public sealed class TestApp : IAsyncDisposable
{
    private readonly Dictionary<string, string?> _settings;
    private Factory? _factory;

    public string ConnectionString { get; }
    public string StoragePath { get; }

    /// <summary>A private folder some levels above <see cref="StoragePath"/>, so that a file written outside the storage is seen.</summary>
    public string StorageRoot { get; }

    /// <summary>For temporary files of a server that runs in its own process.</summary>
    public string TempPath => Path.Combine(StorageRoot, "temp");

    public IReadOnlyDictionary<string, string?> Settings => _settings;

    /// <summary>The server's clock. It keeps its offset over a restart.</summary>
    public TestClock Clock { get; } = new();

    private TestApp(string connectionString, string storageRoot, string storagePath, Dictionary<string, string?> settings)
    {
        ConnectionString = connectionString;
        StorageRoot = storageRoot;
        StoragePath = storagePath;
        _settings = settings;
    }

    /// <summary>Creates an empty database and storage folder without starting the server.</summary>
    public static async Task<TestApp> CreateAsync(IReadOnlyDictionary<string, string?>? settings = null)
    {
        var connection = await PostgresServer.CreateDatabaseAsync();
        var root = Path.Combine(Path.GetTempPath(), "bimplatform-test-files-" + Guid.NewGuid().ToString("N"));
        var storage = Path.Combine(root, "1", "2", "3", "files");
        var all = new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = connection,
            ["Storage:BasePath"] = storage,
        };
        foreach (var (key, value) in settings ?? new Dictionary<string, string?>())
            all[key] = value;
        return new TestApp(connection, root, storage, all);
    }

    /// <summary>Creates the data and starts the server. Startup errors are thrown to the caller.</summary>
    public static async Task<TestApp> StartAsync(IReadOnlyDictionary<string, string?>? settings = null)
    {
        var app = await CreateAsync(settings);
        try
        {
            app.Start();
            return app;
        }
        catch
        {
            await app.DisposeAsync();
            throw;
        }
    }

    public void Start()
    {
        _factory = new Factory(_settings, Clock);
        _ = _factory.Server;
    }

    public async Task StopAsync()
    {
        if (_factory is null) return;
        await _factory.DisposeAsync();
        _factory = null;
    }

    public async Task RestartAsync()
    {
        await StopAsync();
        Start();
    }

    public IServiceProvider Services => Running.Services;

    /// <summary>A new HTTPS client with its own empty cookie jar that does not follow redirects.</summary>
    public HttpClient CreateClient() => Running.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    private Factory Running => _factory ?? throw new InvalidOperationException("The server is not running.");

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        await PostgresServer.DropDatabaseAsync(ConnectionString);
        if (Directory.Exists(StorageRoot))
            Directory.Delete(StorageRoot, recursive: true);
    }

    private sealed class Factory(Dictionary<string, string?> settings, TimeProvider clock) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            foreach (var (key, value) in settings)
                builder.UseSetting(key, value);
            builder.ConfigureTestServices(services => services.AddSingleton(clock));
        }
    }
}
