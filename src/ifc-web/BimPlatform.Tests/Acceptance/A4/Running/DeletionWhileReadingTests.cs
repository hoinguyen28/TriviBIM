using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A4.Running;

/// <summary>Rules 19 and 22 while the background work reads a file or has not come to it.</summary>
[Collection(A4Collection.Name)]
public sealed class DeletionWhileReadingTests(ProjectServer server)
{
    // Takes the server about a second to read.
    private const int ManyWalls = 6000;

    // The ten seconds of the rule start when the reading ends, which a client cannot see.
    private static readonly TimeSpan ReadingAndCleaning = TimeSpan.FromSeconds(30);

    [Theory, Trait("Rule", "A4.19")]
    [InlineData(DeletionScope.Version, true)]
    [InlineData(DeletionScope.Model, true)]
    [InlineData(DeletionScope.Project, true)]
    [InlineData(DeletionScope.Version, false)]
    [InlineData(DeletionScope.Model, false)]
    [InlineData(DeletionScope.Project, false)]
    public async Task A4_19_Deletion_while_the_file_is_read_or_waits(DeletionScope scope, bool isBeingRead)
    {
        var files = StoredFiles.Remember(server.App);
        // Work in front of the queue. A server that reads several files at once reads the second one too, which is also fine.
        var blocker = isBeingRead ? null : await server.NewModelAsync();
        if (blocker is not null) await UploadLargeAsync(blocker, "Parsing");
        var model = await server.NewModelAsync();
        var versionId = await UploadLargeAsync(model, isBeingRead ? "Parsing" : null);

        await scope.DeleteAsync(model, versionId);

        (await model.Caller.GetAsync(scope.PathOf(model, versionId))).ExpectProblem(HttpStatusCode.NotFound, "deleted");
        if (blocker is not null) await DeletionScope.Project.DeleteAsync(blocker);
        await files.ExpectNothingNewAsync("everything was deleted", ReadingAndCleaning);
        await ExpectReadingStillWorksAsync();
        (await model.TryReadVersionAsync(versionId)).ExpectProblem(HttpStatusCode.NotFound, "nothing comes back");
        (await model.TryReadVersionAsync(versionId, "/content")).ExpectProblem(HttpStatusCode.NotFound, "nothing comes back");
        await files.ExpectNothingNewAsync("nothing comes back");
    }

    [Fact, Trait("Rule", "A4.22")]
    public async Task A4_22_Version_that_is_not_read_yet_has_no_content()
    {
        var model = await server.NewModelAsync();
        var versionId = await UploadLargeAsync(model, "Parsing");

        var answers = new[] { await model.TryReadVersionAsync(versionId, "/content"), await model.TryReadVersionAsync(versionId, "/content/elements") };

        await ExpectNotReadAsync(model, versionId);
        foreach (var answer in answers) answer.ExpectProblem(HttpStatusCode.NotFound, "not read yet");
        await model.WaitForStatusAsync(versionId, "Parsed");
        (await model.TryReadVersionAsync(versionId, "/content")).Expect(HttpStatusCode.OK, "read").Json
            .GetProperty("elementCount").GetInt32().Should().Be(ManyWalls);
        await DeletionScope.Project.DeleteAsync(model);
    }

    private static async Task<Guid> UploadLargeAsync(ModelClient model, string? status)
    {
        var versionId = (await model.UploadAsync(UploadBody.Of(IfcText.WithWalls(ManyWalls)))).GetProperty("id").GetGuid();
        if (status is not null) await model.WaitForStatusAsync(versionId, status);
        else await ExpectNotReadAsync(model, versionId);
        return versionId;
    }

    private static async Task ExpectNotReadAsync(ModelClient model, Guid versionId)
    {
        var status = (await model.ReadVersionAsync(versionId)).GetProperty("status").GetString();
        if (status is not ("Uploaded" or "Parsing"))
            throw new XunitException($"Setup: the server was too quick, the version is already {status}. The file must be larger.");
    }

    private async Task ExpectReadingStillWorksAsync()
    {
        var model = await server.NewModelAsync();
        await model.UploadAndReadAsync(UploadBody.Small);
        await DeletionScope.Project.DeleteAsync(model);
    }
}
