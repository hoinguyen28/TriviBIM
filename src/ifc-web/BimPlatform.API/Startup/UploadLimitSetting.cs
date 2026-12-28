using System.Globalization;
using BimPlatform.Application.ModelVersions.Services;

namespace BimPlatform.API.Startup;

public static class UploadLimitSetting
{
    private const string Key = "Storage:MaxUploadBytes";
    private const long Default = 500_000_000;

    public static UploadLimit Read(IConfiguration configuration)
    {
        var value = configuration[Key];
        if (string.IsNullOrWhiteSpace(value))
            return new UploadLimit(Default);
        return long.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var bytes) && bytes > 0
            ? new UploadLimit(bytes)
            : throw new InvalidOperationException($"{Key} must be a positive whole number of bytes.");
    }
}
