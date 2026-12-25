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
        var kept = await manager.CreateProjectAsync("Kept");
        await manager.AddMemberAsync(kept, member, "viewer");
        await manager.UploadSmallFileAsync(kept);
        var rowsBefore = await ProjectRowsAsync();
        var filesBefore = ProjectSnapshot.StoredFiles(server).ToList();

        var deleted = await manager.CreateProjectAsync("Deleted");
        await manager.AddMemberAsync(deleted, member, "engineer");
        await manager.UploadHouseAsync(deleted);
        (await manager.DeleteAsync(ProjectCalls.PathOf(deleted))).Expect(HttpStatusCode.NoContent, "delete");

        foreach (var caller in new[] { manager, session })
        {
            (await caller.GetAsync(ProjectCalls.PathOf(deleted))).ExpectProblem(HttpStatusCode.NotFound, "deleted");
            (await caller.ListProjectsAsync()).Select(p => p.GetProperty("id").GetGuid()).Should().Equal(kept);
        }
        (await manager.DeleteAsync(ProjectCalls.PathOf(deleted))).ExpectProblem(HttpStatusCode.NotFound, "delete again");
        (await ProjectRowsAsync()).Should().Equal(rowsBefore);
        await ExpectStoredFilesAsync(filesBefore);
    }

    // The accounts and sign-ins change with every request; all other tables hold project data.
    private async Task<List<string>> ProjectRowsAsync() =>
        (await SecretScan.DumpAsync(server.App.ConnectionString))
        .Where(row => !row.Contains("UserAccounts", StringComparison.Ordinal) && !row.Contains("SignIns", StringComparison.Ordinal)).ToList();

    // The contract does not say that the stored files are removed before the answer.
    private async Task ExpectStoredFilesAsync(List<string> expected)
    {
        var time = Stopwatch.StartNew();
        while (time.Elapsed < TimeSpan.FromSeconds(5) && !ProjectSnapshot.StoredFiles(server).SequenceEqual(expected))
            await Task.Delay(20);
        ProjectSnapshot.StoredFiles(server).Should().Equal(expected);
    }
}
