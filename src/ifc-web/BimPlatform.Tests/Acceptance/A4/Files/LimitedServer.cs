using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A4.Files;

/// <summary>A server with a small limit for the size of a file.</summary>
public sealed class LimitedServer : AccountServer
{
    public const string SettingName = "Storage:MaxUploadBytes";
    public const int Limit = 3000;

    protected override Dictionary<string, string?> Settings => new() { [SettingName] = Limit.ToString() };

    public async Task<ModelClient> NewModelAsync()
    {
        var root = await SignInAsRootAsync();
        return await ModelClient.CreateAsync(root, await root.CreateProjectAsync());
    }
}
