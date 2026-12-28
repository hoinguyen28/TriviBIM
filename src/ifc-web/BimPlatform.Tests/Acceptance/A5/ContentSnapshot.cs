using System.Text.Json;
using System.Text.Json.Nodes;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Everything that a client can read of a version, without the ids and times that belong to one reading.</summary>
internal static class ContentSnapshot
{
    // Every element is in the list; the single answers cost one request each.
    private const int Details = 25;

    public static async Task<List<string>> TakeAsync(VersionContent content)
    {
        var elements = (await content.ListAsync()).OrderBy(e => e.GetProperty("globalId").GetString(), StringComparer.Ordinal).ToList();
        var lines = new List<string> { Without(await content.InfoAsync(), "id", "versionId", "createdAt") };
        lines.AddRange(elements.Select(e => Without(e, "id")));
        for (var i = 0; i < elements.Count; i += Math.Max(1, elements.Count / Details))
            lines.Add(Without(await content.DetailAsync(elements[i].GetProperty("id").GetGuid()), "id"));
        return lines;
    }

    private static string Without(JsonElement json, params string[] names)
    {
        var copy = JsonNode.Parse(json.GetRawText())!.AsObject();
        foreach (var name in names) copy.Remove(name);
        return copy.ToJsonString();
    }
}
