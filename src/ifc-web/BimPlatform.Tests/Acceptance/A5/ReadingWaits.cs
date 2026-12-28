using System.Diagnostics;
using System.Text.Json;
using BimPlatform.Tests.Acceptance.A3;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A5;

internal static class ReadingWaits
{
    /// <summary>Waits until the version is Parsed or Failed and returns it.</summary>
    public static async Task<JsonElement> WaitForEndAsync(this ModelClient model, Guid versionId, TimeSpan? limit = null)
    {
        var time = Stopwatch.StartNew();
        while (true)
        {
            var version = await model.ReadVersionAsync(versionId);
            if (version.GetProperty("status").GetString() is "Parsed" or "Failed") return version;
            if (time.Elapsed > (limit ?? TimeSpan.FromSeconds(30)))
                throw new XunitException($"The version should be read by now, but it is {version}.");
            await Task.Delay(20);
        }
    }

    public static async Task<string> StatusAsync(this ModelClient model, Guid versionId) =>
        (await model.ReadVersionAsync(versionId)).GetProperty("status").GetString()!;

    public static async Task<Guid> UploadIdAsync(this ModelClient model, UploadBody body) =>
        (await model.UploadAsync(body)).GetProperty("id").GetGuid();

    /// <summary>The same model for a caller of another process or start of the server.</summary>
    public static ModelClient With(this ModelClient model, ApiCaller caller) => new(caller, model.ProjectId, model.Id);
}
