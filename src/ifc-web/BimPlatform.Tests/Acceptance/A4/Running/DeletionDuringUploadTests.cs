using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Running;

/// <summary>Rule 21: the upload has passed the project check when its model or project is deleted.</summary>
[Collection(A4Collection.Name)]
public sealed class DeletionDuringUploadTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A4.21"), Trait("Rule", "A4.18")]
    [InlineData(DeletionScope.Model)]
    [InlineData(DeletionScope.Project)]
    public async Task A4_21_Upload_that_is_half_sent_at_the_deletion_gets_404(DeletionScope scope)
    {
        var files = StoredFiles.Remember(server.App);
        var model = await server.NewModelAsync();
        // Larger than the buffers in front of the server, so that it is at work when the first half is sent.
        var content = await PausedContent.CreateAsync(UploadBody.Of(IfcText.OfSize(4_000_000)).ToHttpContent());
        using var request = new HttpRequestMessage(HttpMethod.Post, model.PathOf("/versions")) { Content = content };
        request.Headers.Add("X-CSRF", "1");
        var upload = model.Caller.Client.SendAsync(request);
        await Task.WhenAny(content.FirstHalfIsSent, upload).WaitAsync(TimeSpan.FromSeconds(10));
        upload.IsCompleted.Should().BeFalse("setup: the server waits for the rest of the file");

        try
        {
            await scope.DeleteAsync(model);
        }
        finally
        {
            content.Continue();
        }

        using var response = await upload;
        response.StatusCode.Should().Be(HttpStatusCode.NotFound, "it was not accepted before the deletion: {0}", await response.Content.ReadAsStringAsync());
        await files.ExpectNothingNewAsync("the upload was refused");
    }

    [Theory, Trait("Rule", "A4.21")]
    [InlineData(DeletionScope.Model, true)]
    [InlineData(DeletionScope.Model, false)]
    [InlineData(DeletionScope.Project, true)]
    [InlineData(DeletionScope.Project, false)]
    public async Task A4_21_Upload_and_deletion_that_meet_in_the_database_leave_nothing(DeletionScope scope, bool uploadIsFirst)
    {
        var files = StoredFiles.Remember(server.App);
        var model = await server.NewModelAsync();
        var seed = await model.UploadAndReadAsync(UploadBody.Small);
        var tables = await HeldWrites.TablesWithAsync(server.App, seed.ToString());
        Task<ApiResponse> Upload() => model.TryUploadAsync(UploadBody.Small);
        Task<ApiResponse> Delete() => model.Caller.DeleteAsync(scope.PathOf(model, seed));

        var (first, second) = await MeetingRequests.RunAsync(server.App, tables,
            uploadIsFirst ? Upload : Delete, uploadIsFirst ? Delete : Upload, secondMustWait: false);

        var (upload, deletion) = uploadIsFirst ? (first, second) : (second, first);
        deletion.Expect(HttpStatusCode.NoContent, "delete");
        if (upload.Status != HttpStatusCode.Created) upload.ExpectProblem(HttpStatusCode.NotFound, "the model is gone");
        (await model.TryReadAsync()).ExpectProblem(HttpStatusCode.NotFound, "deleted");
        await files.ExpectNothingNewAsync("the upload was refused or deleted with the model");
    }
}
