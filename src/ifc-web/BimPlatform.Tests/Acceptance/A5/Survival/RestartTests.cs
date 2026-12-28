using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rules 1, 2 and 4.</summary>
[Collection(RestartCollection.Name)]
public sealed class RestartTests(ReadingServer server) : SurvivalTest(server)
{
    [Theory, Trait("Rule", "A5.2")]
    [InlineData("waiting", true)]
    [InlineData("waiting", false)]
    [InlineData("parsing", true)]
    [InlineData("first element", true)]
    [InlineData("late element", true)]
    [InlineData("late element", false)]
    [InlineData("property", true)]
    public async Task A5_2_Interrupted_version_is_read_after_the_start_as_if_nothing_had_happened(string place, bool isKill)
    {
        var (model, front, other) = (await Server.NewModelAsync(), await Server.NewModelAsync(), await Server.NewModelAsync());
        if (!isKill)
        {
            await Server.KillAsync();
            Server.StartInMemory();
            (model, front) = (Server.Again(model), Server.Again(front));
        }
        var file = ManyWalls.With(await Gate.NewMarkAsync(MarkKind.Stop), place).Body;
        if (place == "waiting") await UploadAndStopAsync(front, MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);
        await Gate.CloseAsync();
        var versionId = await model.UploadIdAsync(file);
        if (place == "waiting") (await model.StatusAsync(versionId)).Should().Be("Uploaded");
        else if (place == "parsing") await model.WaitForStatusAsync(versionId, "Parsing");
        else await Gate.WaitUntilStoppedAsync();

        if (isKill) await Server.KillAsync();
        else await Server.StopAsync();
        await Gate.OpenAsync();
        await Server.StartAsync();

        (model, other) = (Server.Again(model), Server.Again(other));
        (await model.WaitForEndAsync(versionId)).GetProperty("status").GetString().Should().Be("Parsed");
        var uninterrupted = await other.UploadAndReadAsync(file);
        var expected = await ContentSnapshot.TakeAsync(new VersionContent(other, uninterrupted));
        (await ContentSnapshot.TakeAsync(new VersionContent(model, versionId))).Should().Equal(expected);
        expected.Should().HaveCountGreaterThan(ManyWalls.Count, "setup: the file has many elements");
    }

    [Theory, Trait("Rule", "A5.1"), Trait("Rule", "A5.2")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A5_1_Versions_are_read_in_the_order_of_their_uploads_without_a_request(bool isRestarted)
    {
        var models = new[] { await Server.NewModelAsync(), await Server.NewModelAsync(), await Server.NewModelAsync() };
        var front = await Gate.NewMarkAsync(MarkKind.Stop);
        var versions = new List<(ModelClient Model, Guid Id)> { (models[0], await UploadAndStopAsync(models[0], MarkedFile.Of(front).Body)) };
        var marks = new List<ReadingMark> { front };
        foreach (var i in new[] { 1, 2, 0, 2, 1, 0 })
        {
            var mark = await Gate.NewMarkAsync();
            marks.Add(mark);
            versions.Add((models[i], await models[i].UploadIdAsync(MarkedFile.Of(mark).Body)));
        }
        foreach (var (model, id) in versions.Skip(1))
            (await model.StatusAsync(id)).Should().Be("Uploaded", "the first one is still being read");

        if (isRestarted)
        {
            await Server.KillAsync();
            Server.StartInMemory();
        }
        await Gate.OpenAsync();
        // Looks into the database, because a request could be what makes the server start.
        foreach (var mark in marks) await Gate.WaitForAsync(mark);

        (await Gate.SortAsync(marks)).Should().Equal(marks);
        foreach (var (model, id) in versions)
            (await Server.Again(model).WaitForEndAsync(id)).GetProperty("status").GetString().Should().Be("Parsed");
    }

    [Fact, Trait("Rule", "A5.4"), Trait("Rule", "A5.5")]
    public async Task A5_4_Version_that_is_read_or_failed_is_not_read_again()
    {
        var (readModel, failedModel) = (await Server.NewModelAsync(), await Server.NewModelAsync());
        var mark = await Gate.NewMarkAsync();
        var (readFile, failedFile) = (MarkedFile.Of(mark).Body, UploadBody.Of(IfcText.Unreadable()));
        var read = await readModel.UploadAndReadAsync(readFile);
        var failed = await failedModel.UploadAndReadAsync(failedFile, "Failed");
        var content = (await new VersionContent(readModel, read).InfoAsync()).GetRawText();
        var elements = (await new VersionContent(readModel, read).PageAsync("")).GetRawText();
        var message = (await failedModel.ReadVersionAsync(failed)).GetRawText();
        // Another reading would now have another result.
        await File.WriteAllBytesAsync(StoredVersionFile.PathOf(Server.App, failedFile.Content), IfcText.WithWalls(1));

        await Server.KillAsync();
        await Server.StartAsync();
        await ReadAnotherVersionAsync(await Server.NewModelAsync());

        (readModel, failedModel) = (Server.Again(readModel), Server.Again(failedModel));
        (await new VersionContent(readModel, read).InfoAsync()).GetRawText().Should().Be(content);
        (await new VersionContent(readModel, read).PageAsync("")).GetRawText().Should().Be(elements);
        (await failedModel.ReadVersionAsync(failed)).GetRawText().Should().Be(message);
        (await Gate.CountAsync(mark)).Should().Be(1);
    }
}
