using BimPlatform.Tests.Support;
using FluentAssertions;
using Npgsql;

namespace BimPlatform.Tests.Unit;

public class SupportTests
{
    [Fact]
    public async Task Each_test_gets_its_own_database()
    {
        var first = await PostgresServer.CreateDatabaseAsync();
        var second = await PostgresServer.CreateDatabaseAsync();
        try
        {
            await using var connection = new NpgsqlConnection(first);
            await connection.OpenAsync();
            await new NpgsqlCommand("CREATE TABLE only_here(id int)", connection).ExecuteNonQueryAsync();

            await using var other = new NpgsqlConnection(second);
            await other.OpenAsync();
            var found = await new NpgsqlCommand("SELECT to_regclass('only_here') IS NOT NULL", other).ExecuteScalarAsync();
            found.Should().Be(false);
        }
        finally
        {
            await PostgresServer.DropDatabaseAsync(first);
            await PostgresServer.DropDatabaseAsync(second);
        }
    }
}
