using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The requests of one caller about one model. Methods that return data expect success.</summary>
public sealed class ModelClient(ApiCaller caller, Guid projectId, Guid id)
{
    private static readonly TimeSpan ReadingLimit = TimeSpan.FromSeconds(30);

    public ApiCaller Caller => caller;
    public Guid ProjectId => projectId;
    public Guid Id => id;

    public static string NewName() => "Model " + Guid.NewGuid().ToString("N");

    public static Task<ApiResponse> TryCreateAsync(ApiCaller caller, Guid projectId, string name) =>
        caller.PostAsync(ProjectCalls.PathOf(projectId, "/models"), new { name });

    public static async Task<ModelClient> CreateAsync(ApiCaller caller, Guid projectId, string? name = null)
    {
        var model = (await TryCreateAsync(caller, projectId, name ?? NewName())).Expect(HttpStatusCode.Created, "create a model").Json;
        return new ModelClient(caller, projectId, model.GetProperty("id").GetGuid());
    }

    public static async Task<List<JsonElement>> ListAsync(ApiCaller caller, Guid projectId) =>
        (await caller.GetAsync(ProjectCalls.PathOf(projectId, "/models"))).Expect(HttpStatusCode.OK, "list the models")
        .Json.EnumerateArray().ToList();

    public string PathOf(string tail = "") => ProjectCalls.PathOf(projectId, $"/models/{id}{tail}");

    public string PathOf(Guid versionId, string tail = "") => PathOf($"/versions/{versionId}{tail}");

    public Task<ApiResponse> TryReadAsync() => caller.GetAsync(PathOf());

    public async Task<JsonElement> ReadAsync() => (await TryReadAsync()).Expect(HttpStatusCode.OK, "read the model").Json;

    public Task<ApiResponse> TryRenameAsync(string? name) => caller.PutAsync(PathOf(), new { name });

    public Task<ApiResponse> TryDeleteAsync() => caller.DeleteAsync(PathOf());

    public Task<ApiResponse> TryUploadAsync(UploadBody body) => caller.SendAnyAsync("POST", PathOf("/versions"), body);

    public async Task<JsonElement> UploadAsync(UploadBody body) =>
        (await TryUploadAsync(body)).Expect(HttpStatusCode.Created, "upload a version").Json;

    /// <summary>Uploads a version, waits until the server has read it, and returns its id.</summary>
    public async Task<Guid> UploadAndReadAsync(UploadBody body, string expectedStatus = "Parsed")
    {
        var versionId = (await UploadAsync(body)).GetProperty("id").GetGuid();
        await WaitForStatusAsync(versionId, expectedStatus);
        return versionId;
    }

    public async Task WaitForStatusAsync(Guid versionId, string expected)
    {
        var time = Stopwatch.StartNew();
        while (true)
        {
            var version = await ReadVersionAsync(versionId);
            var status = version.GetProperty("status").GetString();
            if (status == expected) return;
            if (status is "Parsed" or "Failed" || time.Elapsed > ReadingLimit)
                throw new XunitException($"Setup: the version should become {expected}, but it is {version}.");
            await Task.Delay(10);
        }
    }

    public Task<ApiResponse> TryReadVersionAsync(Guid versionId, string tail = "") => caller.GetAsync(PathOf(versionId, tail));

    public async Task<JsonElement> ReadVersionAsync(Guid versionId) =>
        (await TryReadVersionAsync(versionId)).Expect(HttpStatusCode.OK, "read the version").Json;

    public async Task<List<JsonElement>> ListVersionsAsync() =>
        (await caller.GetAsync(PathOf("/versions"))).Expect(HttpStatusCode.OK, "list the versions").Json.EnumerateArray().ToList();

    /// <summary>The numbers of the versions, in the order of the answer.</summary>
    public async Task<List<int>> ListNumbersAsync() =>
        (await ListVersionsAsync()).Select(v => v.GetProperty("number").GetInt32()).ToList();

    public Task<ApiResponse> TryDeleteVersionAsync(Guid versionId) => caller.DeleteAsync(PathOf(versionId));

    public async Task DeleteVersionAsync(Guid versionId) =>
        (await TryDeleteVersionAsync(versionId)).Expect(HttpStatusCode.NoContent, "delete the version");

    public async Task<DownloadedFile> DownloadAsync(Guid versionId)
    {
        using var response = await caller.Client.GetAsync(PathOf(versionId, "/download"));
        if (response.StatusCode != HttpStatusCode.OK)
            throw new XunitException($"The download returned {(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        var name = response.Content.Headers.ContentDisposition;
        return new DownloadedFile(name?.FileNameStar ?? name?.FileName?.Trim('"'), await response.Content.ReadAsByteArrayAsync());
    }

    public async Task<Guid> FirstElementAsync(Guid versionId) =>
        (await TryReadVersionAsync(versionId, "/content/elements")).Expect(HttpStatusCode.OK, "list the elements")
        .Json.GetProperty("items")[0].GetProperty("id").GetGuid();
}
