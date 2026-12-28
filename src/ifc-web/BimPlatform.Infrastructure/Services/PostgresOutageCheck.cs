using System.Net.Sockets;
using BimPlatform.Domain.Interfaces.Services;
using Npgsql;

namespace BimPlatform.Infrastructure.Services;

public class PostgresOutageCheck : IOutageCheck
{
    /// <summary>
    /// Classes of SQLSTATE that say nothing about the data: connection, transaction state, sign-in, database missing,
    /// deadlock, resources, object in use, operator intervention, system error.
    /// </summary>
    private static readonly HashSet<string> OutageClasses = ["08", "25", "28", "3D", "40", "53", "55", "57", "58"];

    // EF wraps the errors of the connection, also in an InvalidOperationException.
    public bool IsOutage(Exception exception)
    {
        for (var ex = exception; ex is not null; ex = ex.InnerException)
        {
            if (ex is PostgresException refused) return OutageClasses.Contains(refused.SqlState[..2]);
            if (ex is NpgsqlException or TimeoutException or SocketException) return true;
        }
        return false;
    }
}
