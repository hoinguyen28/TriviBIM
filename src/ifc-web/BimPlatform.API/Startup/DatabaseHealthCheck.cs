using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace BimPlatform.API.Startup;

/// <summary>
/// Opens its own unpooled connection, because a busy or broken pool must not decide whether the database answers.
/// Requests that arrive while a probe runs share it: /health is public and must not use up the connections.
/// </summary>
public class DatabaseHealthCheck(IConfiguration configuration) : IHealthCheck
{
    private const int TimeoutSeconds = 3;
    private readonly Lock _gate = new();
    private Task _probe = Task.CompletedTask;

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        Task probe;
        lock (_gate)
        {
            if (_probe.IsCompleted)
                _probe = ProbeAsync();
            probe = _probe;
        }
        await probe.WaitAsync(cancellationToken);
        return HealthCheckResult.Healthy();
    }

    private async Task ProbeAsync()
    {
        var settings = new NpgsqlConnectionStringBuilder(configuration.GetConnectionString("DefaultConnection"))
        {
            Pooling = false,
            Multiplexing = false,
            Timeout = TimeoutSeconds,
            CommandTimeout = TimeoutSeconds,
        };
        await using var connection = new NpgsqlConnection(settings.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("SELECT 1", connection);
        await command.ExecuteScalarAsync();
    }
}
