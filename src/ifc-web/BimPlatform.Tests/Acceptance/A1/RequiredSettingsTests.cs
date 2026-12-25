using BimPlatform.Tests.Support;
using FluentAssertions;
using Npgsql;

namespace BimPlatform.Tests.Acceptance.A1;

public class RequiredSettingsTests
{
    private const string ConnectionKey = "ConnectionStrings:DefaultConnection";
    private const string StorageKey = "Storage:BasePath";
    private const string Secret = "Zq7-a1-secret-Kx9";

    [Theory, Trait("Rule", "A1.1")]
    [InlineData(ConnectionKey, null)]
    [InlineData(ConnectionKey, "")]
    [InlineData(ConnectionKey, " ")]
    [InlineData(ConnectionKey, "     ")]
    [InlineData(StorageKey, null)]
    [InlineData(StorageKey, "")]
    [InlineData(StorageKey, " ")]
    [InlineData(StorageKey, "     ")]
    public async Task A1_1_Blank_required_setting_stops_startup_and_is_named(string key, string? value)
    {
        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?> { [key] = value });

        var error = await StartupProbe.ExpectStartupErrorAsync(app);

        error.ToString().Should().Contain(key);
    }

    [Theory, Trait("Rule", "A1.1")]
    [InlineData(null)]
    [InlineData("   ")]
    public async Task A1_1_Error_for_missing_storage_does_not_reveal_the_database_password(string? storage)
    {
        var database = await PostgresServer.CreateDatabaseAsync();
        try
        {
            var connection = new NpgsqlConnectionStringBuilder(database);
            // A server that requires a password must still get its own one.
            if (string.IsNullOrEmpty(connection.Password))
                connection.Password = Secret;
            await using var app = await TestApp.CreateAsync(new Dictionary<string, string?>
            {
                [ConnectionKey] = connection.ConnectionString,
                [StorageKey] = storage,
            });

            var text = (await StartupProbe.ExpectStartupErrorAsync(app)).ToString();

            text.Should().Contain(StorageKey);
            text.Should().NotContain(connection.Password);
        }
        finally
        {
            await PostgresServer.DropDatabaseAsync(database);
        }
    }

    [Fact, Trait("Rule", "A1.1")]
    public async Task A1_1_Error_for_missing_connection_does_not_reveal_a_password_from_another_setting()
    {
        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?>
        {
            [ConnectionKey] = " ",
            ["ConnectionStrings:Other"] = $"Host=other.invalid;Username=u;Password={Secret}",
        });

        var text = (await StartupProbe.ExpectStartupErrorAsync(app)).ToString();

        text.Should().Contain(ConnectionKey);
        text.Should().NotContain(Secret);
    }

    [Theory, Trait("Rule", "A1.2")]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("  ", "  ")]
    [InlineData(null, "  ")]
    public async Task A1_2_One_error_names_both_missing_settings(string? connection, string? storage)
    {
        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?>
        {
            [ConnectionKey] = connection,
            [StorageKey] = storage,
        });

        var error = await StartupProbe.ExpectStartupErrorAsync(app);

        StartupProbe.Chain(error).Select(e => e.Message)
            .Should().Contain(m => m.Contains(ConnectionKey) && m.Contains(StorageKey));
    }

    [Fact, Trait("Rule", "A1.Settings")]
    public async Task A1_Settings_Missing_storage_folder_is_created_with_its_parents()
    {
        var root = Path.Combine(Path.GetTempPath(), "bimplatform-a1-" + Guid.NewGuid().ToString("N"));
        var storage = Path.Combine(root, "nested", "files");
        try
        {
            await using var app = await TestApp.StartAsync(new Dictionary<string, string?> { [StorageKey] = storage });

            Directory.Exists(storage).Should().BeTrue();
        }
        finally
        {
            if (Directory.Exists(root))
                Directory.Delete(root, recursive: true);
        }
    }

    [Fact, Trait("Rule", "A1.Settings")]
    public async Task A1_Settings_Existing_storage_folder_keeps_its_files()
    {
        await using var app = await TestApp.CreateAsync();
        Directory.CreateDirectory(app.StoragePath);
        var file = Path.Combine(app.StoragePath, "existing.bin");
        await File.WriteAllTextAsync(file, "keep");

        app.Start();

        (await File.ReadAllTextAsync(file)).Should().Be("keep");
    }
}
