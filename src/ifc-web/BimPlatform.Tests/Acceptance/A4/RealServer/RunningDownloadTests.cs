using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Acceptance.A4.Running;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.RealServer;

/// <summary>Rules 19 and 20 over a real connection, where a client can tell a complete answer from one that was cut off.</summary>
[Collection(RealServerCollection.Name)]
public sealed class RunningDownloadTests(RealServerFixture server)
{
    // Larger than the buffers of the connection, so that the server still reads the file at the deletion.
    private const int FileSize = 40_000_000;

    [Theory, Trait("Rule", "A4.20"), Trait("Rule", "A4.19")]
    [InlineData(DeletionScope.Version)]
    [InlineData(DeletionScope.Model)]
    [InlineData(DeletionScope.Project)]
    public async Task A4_20_Download_that_runs_at_the_deletion_is_right_or_not_complete(DeletionScope scope)
    {
        var files = StoredFiles.Remember(server.App);
        var model = await server.NewModelAsync();
        var content = IfcText.OfSize(FileSize);
        var versionId = await model.UploadAndReadAsync(UploadBody.Of(content));

        using (var response = await model.Caller.Client.GetAsync(model.PathOf(versionId, "/download"), HttpCompletionOption.ResponseHeadersRead))
        {
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            await scope.DeleteAsync(model, versionId);
            (await model.Caller.GetAsync(scope.PathOf(model, versionId))).ExpectProblem(HttpStatusCode.NotFound, "deleted");
            // A server that uses a name again would now put other bytes under the open download.
            if (scope == DeletionScope.Version) await model.UploadAsync(UploadBody.Of(IfcText.OfSize(FileSize)));

            if (await ReadToEndAsync(response) is { } received)
                received.AsSpan().SequenceEqual(content).Should().BeTrue("a complete answer has the bytes of the version");
        }

        if (scope == DeletionScope.Version) await DeletionScope.Model.DeleteAsync(model);
        await files.ExpectNothingNewAsync("the download has ended", TimeSpan.FromSeconds(20));
    }

    /// <summary>The body, or null when the server stopped before its end.</summary>
    private static async Task<byte[]?> ReadToEndAsync(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadAsByteArrayAsync();
        }
        catch (Exception error) when (error is HttpRequestException or IOException)
        {
            return null;
        }
    }
}
