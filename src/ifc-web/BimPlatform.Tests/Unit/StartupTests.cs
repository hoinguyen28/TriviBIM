using BimPlatform.Tests.Support;
using FluentAssertions;
using Npgsql;

namespace BimPlatform.Tests.Unit;

public class StartupTests
{
    [Fact]
    public async Task Missing_database_is_not_created()
    {
        await using var app = await TestApp.CreateAsync();
        await PostgresServer.DropDatabaseAsync(app.ConnectionString);

        app.Invoking(a => a.Start()).Should().Throw<PostgresException>().Which.SqlState.Should().Be("3D000");
    }

    [Fact]
    public async Task Unreadable_connection_string_is_reported_without_quoting_it()
    {
        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?>
        {
            ["ConnectionStrings:DefaultConnection"] = "Host=db;Password=first;secretpart;Database=x",
        });

        app.Invoking(a => a.Start()).Should().Throw<InvalidOperationException>()
            .Where(ex => ex.ToString().Contains("ConnectionStrings:DefaultConnection") && !ex.ToString().Contains("secretpart"));
    }
}
