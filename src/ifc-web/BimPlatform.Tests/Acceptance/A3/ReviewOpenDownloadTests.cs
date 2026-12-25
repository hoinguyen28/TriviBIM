using System.Net;
using FluentAssertions;
using FluentAssertions.Execution;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>A deletion while a member still reads the file, for example over a slow line.</summary>
[Collection(A3Collection.Name)]
public sealed class ReviewOpenDownloadTests(ProjectServer server)
{
    // Larger than every buffer between the server and a client that does not read.
    private const int LargeFile = 8_000_000;

    [Theory, Trait("Rule", "A3.2"), Trait("Rule", "A3.11"), Trait("Rule", "A4.19")]
    [InlineData("")]
    [InlineData("/models/{modelId}")]
    [InlineData("/models/{modelId}/versions/{versionId}")]
    public async Task A3_11_Open_download_of_a_viewer_does_not_stop_the_deletion(string tail)
    {
        var cast = await server.CastAsync();
        var files = StoredFiles.Remember(server.App);
        var model = await server.NewModelAsync();
        await cast.ManagerSession.AddMemberAsync(model.ProjectId, cast.Viewer, "viewer");
        var versionId = await model.UploadAndReadAsync(UploadBody.Of(IfcText.OfSize(LargeFile)));
        var ids = ProjectIds.Unknown() with { ProjectId = model.ProjectId, ModelId = model.Id, VersionId = versionId };
        var path = ids.Fill(AccessMatrix.Project + tail);

        ApiResponse response, meanwhile;
        using (await cast[Who.Viewer][0].Caller.Client.GetAsync(model.PathOf(versionId, "/download"), HttpCompletionOption.ResponseHeadersRead))
        {
            response = await cast.ManagerSession.DeleteAsync(path);
            meanwhile = await cast.ManagerSession.GetAsync(path);
        }

        using var scope = new AssertionScope();
        response.Status.Should().Be(HttpStatusCode.NoContent, "the manager may delete: {0}", response);
        meanwhile.Status.Should().Be(HttpStatusCode.NotFound, "it is gone also while the download is open: {0}", meanwhile);
        var again = await cast.ManagerSession.DeleteAsync(path);
        again.Status.Should().Be(HttpStatusCode.NotFound, "it was deleted: {0}", again);
        await files.ExpectNothingNewAsync("the download has ended");
    }
}
