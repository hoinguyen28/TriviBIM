using System.Diagnostics;
using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

[Collection(A3Collection.Name)]
public sealed class ProjectDeletionTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A3.11")]
    public async Task A3_11_Deleting_a_project_removes_its_members_files_and_models_and_nothing_else()
    {
        var (_, manager) = await server.NewUserAsync();
        var (member, session) = await server.NewUserAsync();
        using var _1 = manager;
        using var _2 = session;
        var kept = await server.CreateProjectAsync(manager, "Kept");
        await manager.AddMemberAsync(kept, member, "viewer");
        var keptModel = await ModelClient.CreateAsync(manager, kept);
        var keptVersion = await keptModel.UploadAndReadAsync(UploadBody.Small);
        var rowsBefore = await ProjectRowsAsync();
        var files = StoredFiles.Remember(server.App);

        var deleted = await server.CreateProjectAsync(manager, "Deleted");
        await manager.AddMemberAsync(deleted, member, "engineer");
        await (await ModelClient.CreateAsync(manager, deleted)).UploadAndReadAsync(UploadBody.House);
        files.New.Should().NotBeEmpty("otherwise the check below would prove nothing");
        (await manager.DeleteAsync(ProjectCalls.PathOf(deleted))).Expect(HttpStatusCode.NoContent, "delete");

        foreach (var caller in new[] { manager, session })
        {
            (await caller.GetAsync(ProjectCalls.PathOf(deleted))).ExpectProblem(HttpStatusCode.NotFound, "deleted");
            (await caller.ListProjectsAsync()).Select(p => p.GetProperty("id").GetGuid()).Should().Equal(kept);
        }
        (await manager.DeleteAsync(ProjectCalls.PathOf(deleted))).ExpectProblem(HttpStatusCode.NotFound, "delete again");
        await files.ExpectNothingNewAsync("the project was deleted");
        await ExpectRowsAsync(rowsBefore);
        (await keptModel.TryReadVersionAsync(keptVersion, "/download")).Expect(HttpStatusCode.OK, "the file of the other project");
    }

    // The accounts and sign-ins change with every request; all other tables hold project data.
    private async Task<List<string>> ProjectRowsAsync() =>
        (await SecretScan.DumpAsync(server.App.ConnectionString))
        .Where(row => !row.Contains("UserAccounts", StringComparison.Ordinal) && !row.Contains("SignIns", StringComparison.Ordinal)).ToList();

    // The server may remember a stored file until it is removed, which can be after the answer.
    private async Task ExpectRowsAsync(List<string> expected)
    {
        var time = Stopwatch.StartNew();
        while (time.Elapsed < TimeSpan.FromSeconds(5) && !(await ProjectRowsAsync()).SequenceEqual(expected))
            await Task.Delay(50);
        (await ProjectRowsAsync()).Should().Equal(expected);
    }
}
