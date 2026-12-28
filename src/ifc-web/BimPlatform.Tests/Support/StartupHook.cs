using System.Globalization;

/// <summary>
/// .NET runs this at the start of the server process when DOTNET_STARTUP_HOOKS names the test assembly. Windows has no
/// other way to give one process another language. The runtime asks for this name and for no namespace.
/// </summary>
internal static class StartupHook
{
    public const string CultureVariable = "BIMPLATFORM_TEST_CULTURE";

    public static void Initialize()
    {
        if (Environment.GetEnvironmentVariable(CultureVariable) is not { Length: > 0 } name) return;
        var culture = CultureInfo.GetCultureInfo(name);
        CultureInfo.CurrentCulture = CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = culture;
    }
}
