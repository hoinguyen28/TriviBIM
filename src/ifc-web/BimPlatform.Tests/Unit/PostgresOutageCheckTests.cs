using BimPlatform.Infrastructure.Services;
using FluentAssertions;
using Npgsql;

namespace BimPlatform.Tests.Unit;

public class PostgresOutageCheckTests
{
    [Theory]
    [InlineData("57P01", true)]
    [InlineData("53300", true)]
    [InlineData("40P01", true)]
    [InlineData("22021", false)]
    [InlineData("23505", false)]
    [InlineData("54000", false)]
    [InlineData("P0001", false)]
    public void The_state_tells_an_outage_from_refused_data(string state, bool expected)
        => IsOutage(new InvalidOperationException("wrapped", new PostgresException("text", "ERROR", "ERROR", state)))
            .Should().Be(expected);

    [Fact]
    public void A_lost_connection_is_an_outage()
        => IsOutage(new InvalidOperationException("wrapped", new NpgsqlException("lost"))).Should().BeTrue();

    [Fact]
    public void Another_error_is_none() => IsOutage(new InvalidOperationException()).Should().BeFalse();

    private static bool IsOutage(Exception exception) => new PostgresOutageCheck().IsOutage(exception);
}
