namespace BimPlatform.API.Startup;

public static class RequiredSettings
{
    private static readonly string[] Keys = ["ConnectionStrings:DefaultConnection", "Storage:BasePath"];

    public static void Validate(IConfiguration configuration)
    {
        var missing = Keys.Where(key => string.IsNullOrWhiteSpace(configuration[key])).ToArray();
        if (missing.Length > 0)
            throw new InvalidOperationException($"Required settings are missing: {string.Join(", ", missing)}.");
    }
}
