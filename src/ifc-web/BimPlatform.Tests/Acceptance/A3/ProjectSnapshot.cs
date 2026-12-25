using System.Net;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Everything a request could change in a project: its data as an administrator sees it and all stored files.</summary>
internal static class ProjectSnapshot
{
    public static async Task<string> TakeAsync(ProjectServer server, params Guid[] projectIds)
    {
        var admin = (await server.CastAsync()).AdminSession;
        var parts = new List<string>();
        foreach (var projectId in projectIds)
        foreach (var tail in new[] { "", "/members", "/ifc-files" })
            parts.Add((await admin.GetAsync(ProjectCalls.PathOf(projectId, tail))).Expect(HttpStatusCode.OK, "nothing was deleted").Body);
        parts.AddRange(StoredFiles(server));
        return string.Join("\n", parts);
    }

    public static IEnumerable<string> StoredFiles(ProjectServer server) =>
        new DirectoryInfo(server.App.StoragePath).EnumerateFiles("*", SearchOption.AllDirectories)
            .Select(f => $"{f.FullName} {f.Length}").Order(StringComparer.Ordinal);
}
