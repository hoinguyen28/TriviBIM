using System.Net;
using FluentAssertions;
using FluentAssertions.Execution;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>A deletion while a member still reads the file, for example over a slow line.</summary>
[Collection(A3Collection.Name)]
public sealed class ReviewOpenDownloadTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.2"), Trait("Rule", "A3.11")]
    [InlineData("")]
    [InlineData("/ifc-files/{fileId}")]
    public async Task A3_11_Open_download_of_a_viewer_does_not_stop_the_deletion(string tail)
    {
        var cast = await server.CastAsync();
        var filesBefore = ProjectSnapshot.StoredFiles(server).ToList();
        var projectId = await cast.ManagerSession.CreateProjectAsync();
        await cast.ManagerSession.AddMemberAsync(projectId, cast.Viewer, "viewer");
        var ids = ProjectIds.Unknown() with { ProjectId = projectId, FileId = await UploadLargeFileAsync(cast.ManagerSession, projectId) };

        ApiResponse response;
        using (await cast[Who.Viewer][0].Caller.Client.GetAsync(
                   ids.Fill(AccessMatrix.Project + "/ifc-files/{fileId}/download"), HttpCompletionOption.ResponseHeadersRead))
            response = await cast.ManagerSession.DeleteAsync(ids.Fill(AccessMatrix.Project + tail));

        using var scope = new AssertionScope();
        response.Status.Should().Be(HttpStatusCode.NoContent, "the manager may delete: {0}", response);
        var again = await cast.ManagerSession.DeleteAsync(ids.Fill(AccessMatrix.Project + tail));
        again.Status.Should().Be(HttpStatusCode.NotFound, "it was deleted: {0}", again);
        for (var i = 0; i < 250 && !ProjectSnapshot.StoredFiles(server).SequenceEqual(filesBefore); i++)
            await Task.Delay(20);
        ProjectSnapshot.StoredFiles(server).Should().Equal(filesBefore);
    }

    // Larger than every buffer between the server and a client that does not read.
    private static async Task<Guid> UploadLargeFileAsync(ApiCaller manager, Guid projectId)
    {
        var upload = await manager.SendAnyAsync("POST", ProjectCalls.PathOf(projectId, "/ifc-files"), new UploadBody("file", "large.ifc", new byte[8_000_000]));
        var fileId = upload.Expect(HttpStatusCode.Created, "upload").Json.GetProperty("id").GetGuid();
        for (var i = 0; i < 1000; i++)
        {
            var file = await manager.GetAsync(ProjectCalls.PathOf(projectId, $"/ifc-files/{fileId}"));
            if (file.Json.GetProperty("status").GetString() is "Failed" or "Parsed") return fileId;
            await Task.Delay(20);
        }
        throw new XunitException("Setup: the server did not finish reading the file.");
    }
}
