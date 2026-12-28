using System.Text.Json;
using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

internal static class MissingFile
{
    /// <summary>Uploads a version whose stored file goes while it waits, and returns the version when it is read.</summary>
    public static async Task<JsonElement> ReadAsync(ReadingServer server, ModelClient model)
    {
        var front = await server.NewModelAsync();
        await server.Gate.CloseAsync();
        await front.UploadAsync(MarkedFile.Of(await server.Gate.NewMarkAsync(MarkKind.Stop)).Body);
        await server.Gate.WaitUntilStoppedAsync();
        var file = MarkedFile.Of(await server.Gate.NewMarkAsync()).Body;
        var versionId = await model.UploadIdAsync(file);
        File.Delete(StoredVersionFile.PathOf(server.App, file.Content));
        await server.Gate.OpenAsync();
        return await model.WaitForEndAsync(versionId);
    }
}
