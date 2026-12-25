using System.Net;
using System.Security.Cryptography;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Everything a request could change in projects: their data and files as an administrator sees them, and new stored files.</summary>
internal sealed class ProjectSnapshot
{
    private readonly ProjectServer _server;
    private readonly Guid[] _projectIds;
    private readonly string _data;
    private readonly StoredFiles _files;

    private ProjectSnapshot(ProjectServer server, Guid[] projectIds, string data)
    {
        (_server, _projectIds, _data) = (server, projectIds, data);
        _files = StoredFiles.Remember(server.App);
    }

    public static async Task<ProjectSnapshot> TakeAsync(ProjectServer server, params Guid[] projectIds) =>
        new(server, projectIds, await ReadAsync(server, projectIds));

    public async Task ExpectUnchangedAsync()
    {
        (await ReadAsync(_server, _projectIds)).Should().Be(_data, "a refused request changes nothing");
        await _files.ExpectNothingNewAsync("after a refused request");
    }

    private static async Task<string> ReadAsync(ProjectServer server, Guid[] projectIds)
    {
        var admin = (await server.CastAsync()).AdminSession;
        var parts = new List<string>();
        foreach (var projectId in projectIds)
        {
            foreach (var tail in new[] { "", "/members", "/models" })
                parts.Add((await admin.GetAsync(ProjectCalls.PathOf(projectId, tail))).Expect(HttpStatusCode.OK, "nothing was deleted").Body);
            foreach (var model in await ModelClient.ListAsync(admin, projectId))
                await AddVersionsAsync(new ModelClient(admin, projectId, model.GetProperty("id").GetGuid()));
        }
        return string.Join("\n", parts);

        async Task AddVersionsAsync(ModelClient model)
        {
            foreach (var version in await model.ListVersionsAsync())
            {
                var file = await model.DownloadAsync(version.GetProperty("id").GetGuid());
                parts.Add($"{version.GetRawText()} {file.Name} {Convert.ToHexString(SHA256.HashData(file.Content))}");
            }
        }
    }
}
