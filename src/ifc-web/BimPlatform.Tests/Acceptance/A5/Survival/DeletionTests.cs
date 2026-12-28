using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Acceptance.A4.Running;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rule 8.</summary>
[Collection(SurvivalCollection.Name)]
public sealed class DeletionTests(ReadingServer server) : SurvivalTest(server)
{
    [Theory, Trait("Rule", "A5.8")]
    [InlineData(DeletionScope.Version)]
    [InlineData(DeletionScope.Model)]
    [InlineData(DeletionScope.Project)]
    public async Task A5_8_Version_deleted_after_a_start_is_not_read_and_does_not_come_back(DeletionScope scope)
    {
        var files = StoredFiles.Remember(Server.App);
        var (reading, waiting, other) = (await Server.NewModelAsync(), await Server.NewModelAsync(), await Server.NewModelAsync());
        var (readingMark, waitingMark) = (await Gate.NewMarkAsync(MarkKind.Stop), await Gate.NewMarkAsync());
        var readingId = await UploadAndStopAsync(reading, ManyWalls.With(readingMark, "late element").Body);
        var waitingId = await waiting.UploadIdAsync(MarkedFile.Of(waitingMark).Body);
        await Server.KillAsync();
        await Gate.CloseAsync();
        await Server.StartAsync();
        await Gate.WaitUntilStoppedAsync();
        (reading, waiting) = (Server.Again(reading), Server.Again(waiting));

        await scope.DeleteAsync(waiting, waitingId);
        // The deletion may have to wait for the database, which stands still only because of the gate.
        var deletion = scope.DeleteAsync(reading, readingId);
        await Task.WhenAny(deletion, Task.Delay(TimeSpan.FromSeconds(1)));
        await Gate.OpenAsync();
        await deletion;

        await ReadAnotherVersionAsync(other);
        await ExpectGoneAsync();
        if (scope == DeletionScope.Version)
        {
            await Server.KillAsync();
            await Server.StartAsync();
            await ReadAnotherVersionAsync(other);
            await ExpectGoneAsync();
        }
        (await Gate.CountAsync(waitingMark)).Should().Be(0, "a deleted version is not read");
        await DeletionScope.Project.DeleteAsync(Server.Again(other));
        await files.ExpectNothingNewAsync("everything was deleted");

        async Task ExpectGoneAsync()
        {
            foreach (var (model, id) in new[] { (reading, readingId), (waiting, waitingId) })
                (await Server.Again(model).TryReadVersionAsync(id)).ExpectProblem(HttpStatusCode.NotFound, "deleted");
            foreach (var text in new[] { readingMark.Key, waitingMark.Key, ManyWalls.Name(readingMark) })
                (await Gate.VisibleRowsAsync(text)).Should().BeEmpty("nothing of a deleted version stays");
        }
    }

    [Theory, Trait("Rule", "A5.8")]
    [InlineData(DeletionScope.Version)]
    [InlineData(DeletionScope.Model)]
    [InlineData(DeletionScope.Project)]
    public async Task A5_8_Version_deleted_before_anything_of_it_is_stored_leaves_nothing(DeletionScope scope)
    {
        var (model, other) = (await Server.NewModelAsync(), await Server.NewModelAsync());
        var mark = await Gate.NewMarkAsync();
        var versionId = await model.UploadIdAsync(ManyWalls.With(mark, "first element").Body);
        await model.WaitForStatusAsync(versionId, "Parsing");

        await scope.DeleteAsync(model, versionId);

        await ReadAnotherVersionAsync(other);
        (await model.TryReadVersionAsync(versionId)).ExpectProblem(HttpStatusCode.NotFound, "deleted");
        foreach (var text in new[] { mark.Key, ManyWalls.Name(mark) })
            (await Gate.VisibleRowsAsync(text)).Should().BeEmpty("nothing of a deleted version comes back");
    }

    [Fact, Trait("Rule", "A5.8"), Trait("Rule", "A5.2")]
    public async Task A5_8_Version_deleted_just_before_a_kill_does_not_come_back_and_the_next_one_is_read()
    {
        var (reading, waiting) = (await Server.NewModelAsync(), await Server.NewModelAsync());
        var (deletedMark, nextMark) = (await Gate.NewMarkAsync(), await Gate.NewMarkAsync());
        var readingId = await UploadAndStopAsync(reading, MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);
        var deleted = await waiting.UploadIdAsync(MarkedFile.Of(deletedMark).Body);
        var next = await waiting.UploadIdAsync(MarkedFile.Of(nextMark).Body);

        await waiting.DeleteVersionAsync(deleted);
        await Server.KillAsync();
        await Server.StartAsync();

        (await Server.Again(waiting).WaitForEndAsync(next)).GetProperty("status").GetString().Should().Be("Parsed");
        (await Server.Again(reading).StatusAsync(readingId)).Should().Be("Parsed");
        (await Server.Again(waiting).TryReadVersionAsync(deleted)).ExpectProblem(HttpStatusCode.NotFound, "deleted");
        (await Gate.CountAsync(deletedMark)).Should().Be(0);
    }
}
