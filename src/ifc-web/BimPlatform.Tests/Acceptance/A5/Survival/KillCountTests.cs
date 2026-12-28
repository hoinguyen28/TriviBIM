using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rule 3, and the three different messages of rule 9.</summary>
[Collection(SurvivalCollection.Name)]
public sealed class KillCountTests(ReadingServer server) : SurvivalTest(server)
{
    [Fact, Trait("Rule", "A5.3"), Trait("Rule", "A5.9"), Trait("Rule", "A5.4")]
    public async Task A5_3_Version_fails_after_three_kills_while_it_was_read_and_normal_stops_do_not_count()
    {
        var (model, other) = (await Server.NewModelAsync(), await Server.NewModelAsync());
        var (mark, waitingMark) = (await Gate.NewMarkAsync(MarkKind.Stop), await Gate.NewMarkAsync());
        var versionId = await UploadAndStopAsync(model, MarkedFile.Of(mark).Body);
        var waiting = await other.UploadIdAsync(MarkedFile.Of(waitingMark).Body);

        await Server.KillAsync();
        await StopNormallyWhileReadingAsync();
        await StartAndWaitForReadingAsync();
        await Server.KillAsync();
        await StopNormallyWhileReadingAsync();
        await StartAndWaitForReadingAsync();
        (await Server.Again(model).StatusAsync(versionId)).Should().Be("Parsing", "it was killed only twice");
        (await Gate.CountAsync(waitingMark)).Should().Be(0, "the versions are read in their order");
        var readings = await Gate.CountAsync(mark);
        await Server.KillAsync();
        await Server.StartAsync();

        var version = await Server.Again(model).WaitForEndAsync(versionId);
        (await Server.Again(other).WaitForEndAsync(waiting)).GetProperty("status").GetString().Should().Be("Parsed", "it only waited at the kills");
        (await Gate.CountAsync(mark)).Should().Be(readings, "there is no fourth try");
        await ExpectThreeMessagesAsync(ServerMessage.Of(version, Server.App));

        await Server.KillAsync();
        await Server.StartAsync();
        await ReadAnotherVersionAsync(other);
        (await Server.Again(model).ReadVersionAsync(versionId)).GetRawText().Should().Be(version.GetRawText(), "it stays as it is");
        (await Gate.CountAsync(mark)).Should().Be(readings);
    }

    [Fact, Trait("Rule", "A5.3"), Trait("Rule", "A5.2")]
    public async Task A5_3_Third_try_can_succeed_and_kills_count_for_each_version_alone()
    {
        var model = await Server.NewModelAsync();
        var first = await UploadAndStopAsync(model, MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);
        var second = await model.UploadIdAsync(MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);

        for (var i = 0; i < 2; i++)
        {
            await Server.KillAsync();
            await StartAndWaitForReadingAsync();
        }
        await Gate.OpenAsync();
        (await Server.Again(model).WaitForEndAsync(first)).GetProperty("status").GetString().Should().Be("Parsed", "it was killed only twice");
        (await Server.Again(model).WaitForEndAsync(second)).GetProperty("status").GetString().Should().Be("Parsed");
        // The kills of the first version must not stand against the next one.
        var third = await UploadAndStopAsync(Server.Again(model), MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);
        await Server.KillAsync();
        await Server.StartAsync();

        (await Server.Again(model).WaitForEndAsync(third)).GetProperty("status").GetString().Should().Be("Parsed", "it was killed once");
    }

    private async Task StartAndWaitForReadingAsync()
    {
        await Gate.CloseAsync();
        await Server.StartAsync();
        await Gate.WaitUntilStoppedAsync();
    }

    private async Task StopNormallyWhileReadingAsync()
    {
        await Gate.CloseAsync();
        Server.StartInMemory();
        await Gate.WaitUntilStoppedAsync();
        await Server.StopAsync();
        await Gate.LetDatabaseFinishAsync();
    }

    private async Task ExpectThreeMessagesAsync(string interrupted)
    {
        var model = await Server.NewModelAsync();
        var unreadable = await model.WaitForEndAsync(await model.UploadIdAsync(UploadBody.Of(IfcText.Unreadable())));
        var missing = await MissingFile.ReadAsync(Server, model);

        new[] { interrupted, ServerMessage.Of(unreadable, Server.App), ServerMessage.Of(missing, Server.App) }.Should().OnlyHaveUniqueItems();
    }
}
