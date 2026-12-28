using System.Net;
using System.Text.Json;
using BimPlatform.Tests.Acceptance.A3;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>What the server answers about a version that it has read. All methods expect success.</summary>
internal sealed class VersionContent(ModelClient model, Guid versionId)
{
    private const int PageSize = 50;

    /// <summary>Uploads the file to a new project and waits until it is read.</summary>
    public static Task<VersionContent> ReadAsync(ProjectServer server, IfcFile file) => ReadAsync(server, file.Body);

    public static async Task<VersionContent> ReadAsync(ProjectServer server, UploadBody body)
    {
        var model = await server.NewModelAsync();
        return new VersionContent(model, await model.UploadAndReadAsync(body));
    }

    public Task<JsonElement> InfoAsync() => GetAsync(model.PathOf(versionId, "/content"));

    /// <summary>One answer of the element list, with the query values as they stand in the address.</summary>
    public Task<JsonElement> PageAsync(string query) => GetAsync(model.PathOf(versionId, "/content/elements?" + query));

    /// <summary>The elements of all pages.</summary>
    public async Task<List<JsonElement>> ListAsync()
    {
        var items = new List<JsonElement>();
        for (var page = 1;; page++)
        {
            var answer = await PageAsync($"page={page}&pageSize={PageSize}");
            items.AddRange(answer.GetProperty("items").EnumerateArray());
            if (!answer.GetProperty("hasNextPage").GetBoolean()) return items;
        }
    }

    /// <summary>The GlobalIds that a query finds, sorted.</summary>
    public async Task<List<string>> FindIdsAsync(string query) =>
        (await PageAsync(query)).GetProperty("items").EnumerateArray()
        .Select(i => i.GetProperty("globalId").GetString()!).Order(StringComparer.Ordinal).ToList();

    public async Task<JsonElement> ItemAsync(string globalId) =>
        (await PageAsync("globalId=" + Uri.EscapeDataString(globalId))).GetProperty("items").EnumerateArray().ToList() is [var item]
            ? item : throw new XunitException($"The element list should find one element with the GlobalId {globalId}.");

    public async Task<JsonElement> DetailAsync(string globalId) => await DetailAsync((await ItemAsync(globalId)).GetProperty("id").GetGuid());

    public Task<JsonElement> DetailAsync(Guid elementId) => GetAsync(ProjectCalls.PathOf(model.ProjectId, $"/elements/{elementId}"));

    public async Task<List<ReadProperty>> PropertiesAsync(string globalId) => PropertiesOf(await DetailAsync(globalId));

    public static List<ReadProperty> PropertiesOf(JsonElement detail) =>
        detail.GetProperty("propertySets").EnumerateArray().SelectMany(set => set.GetProperty("properties").EnumerateArray()
            .Select(p => new ReadProperty(
                set.GetProperty("setName").GetString()!, p.GetProperty("name").GetString()!,
                p.GetProperty("value").GetString(), p.GetProperty("unit").GetString(), p.GetProperty("dataType").GetString()!))).ToList();

    private async Task<JsonElement> GetAsync(string path) => (await model.Caller.GetAsync(path)).Expect(HttpStatusCode.OK, "read the content").Json;
}
