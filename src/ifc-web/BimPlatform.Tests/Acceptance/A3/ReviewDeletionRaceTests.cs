using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Requests that meet a deletion. The second request passes the project check before the deletion is finished.</summary>
[Collection(A3Collection.Name)]
public sealed class ReviewDeletionRaceTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.4"), Trait("Rule", "A3.11")]
    [InlineData("DELETE", "")]
    [InlineData("PUT", "")]
    [InlineData("POST", "/members")]
    [InlineData("PUT", "/members/{userId}")]
    [InlineData("DELETE", "/members/{userId}")]
    public async Task A3_11_Request_during_the_deletion_of_the_project_is_no_server_error(string method, string tail)
    {
        var (deleted, second) = await DuringDeletionAsync(method, tail, secondMustWait: true);

        deleted.Expect(HttpStatusCode.NoContent, "delete the project");
        second.Expect(HttpStatusCode.NotFound, "the project is gone");
    }

    [Theory, Trait("Rule", "A3.4"), Trait("Rule", "A3.11"), Trait("Rule", "A4.21")]
    [InlineData("POST", "/models")]
    [InlineData("PUT", "/models/{modelId}")]
    [InlineData("DELETE", "/models/{modelId}")]
    [InlineData("POST", "/models/{modelId}/versions")]
    [InlineData("DELETE", "/models/{modelId}/versions/{versionId}")]
    public async Task A3_11_Model_request_during_the_deletion_of_the_project_is_done_before_it_or_404(string method, string tail)
    {
        await server.CastAsync();
        var files = StoredFiles.Remember(server.App);

        var (deleted, second) = await DuringDeletionAsync(method, tail, secondMustWait: false);

        deleted.Expect(HttpStatusCode.NoContent, "delete the project");
        if ((int)second.Status is < 200 or >= 300) second.ExpectProblem(HttpStatusCode.NotFound, "the project is gone");
        await files.ExpectNothingNewAsync("the project is gone");
    }

    [Fact, Trait("Rule", "A3.16"), Trait("Rule", "A4.12")]
    public async Task A3_16_Deleting_a_file_twice_at_once_is_no_server_error()
    {
        var model = await server.NewModelAsync();
        var versionId = await model.UploadAndReadAsync(UploadBody.Small);
        Task<ApiResponse> Delete() => model.TryDeleteVersionAsync(versionId);

        var (first, second) = await MeetingRequests.RunAsync(server.App,
            await HeldWrites.TablesWithAsync(server.App, versionId.ToString()), Delete, Delete, secondMustWait: false);

        new[] { first, second }.Should().Contain(r => r.Status == HttpStatusCode.NoContent)
            .And.OnlyContain(r => r.Status == HttpStatusCode.NoContent || r.Status == HttpStatusCode.NotFound, "{0} | {1}", first, second);
    }

    private async Task<(ApiResponse Deleted, ApiResponse Second)> DuringDeletionAsync(string method, string tail, bool secondMustWait)
    {
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        var path = AccessMatrix.Project + tail;
        var body = SampleBodies.For(AccessMatrix.Find(method, path), cast.Spare.Username).Valid;
        return await MeetingRequests.RunAsync(server.App, ["\"ProjectMembers\""],
            () => cast.ManagerSession.DeleteAsync(ProjectCalls.PathOf(project.ProjectId)),
            () => cast.ManagerSession.SendAnyAsync(method, project.Fill(path), body), secondMustWait);
    }
}
