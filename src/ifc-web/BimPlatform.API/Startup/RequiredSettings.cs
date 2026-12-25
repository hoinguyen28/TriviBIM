using Npgsql;

namespace BimPlatform.API.Startup;

public static class RequiredSettings
{
    private const string Connection = "ConnectionStrings:DefaultConnection";
    private static readonly string[] Keys = [Connection, "Storage:BasePath"];

    public static void Validate(IConfiguration configuration)
    {
        var missing = Keys.Where(key => string.IsNullOrWhiteSpace(configuration[key])).ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException($"Required settings are missing: {string.Join(", ", missing)}.");

        try
        {
            _ = new NpgsqlConnectionStringBuilder(configuration[Connection]);
        }
        catch (Exception ex) when (ex is ArgumentException or FormatException)
        {
            // The parser's own message can quote a part of the password, so it is not passed on.
            throw new InvalidOperationException($"{Connection} is not a valid PostgreSQL connection string.");
        }
    }
}
