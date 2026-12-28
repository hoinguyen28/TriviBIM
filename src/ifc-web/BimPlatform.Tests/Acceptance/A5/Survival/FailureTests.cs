using System.Diagnostics;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rules 5 and 9.</summary>
[Collection(SurvivalCollection.Name)]
public sealed class FailureTests(ReadingServer server) : SurvivalTest(server)
{
    // One try takes a moment. Several tries with pauses between them take longer.
    private static readonly TimeSpan OneTry = TimeSpan.FromSeconds(8);

    [Fact, Trait("Rule", "A5.5"), Trait("Rule", "A5.9")]
    public async Task A5_5_Unreadable_file_fails_at_the_first_try_and_the_next_version_is_read()
    {
        var model = await Server.NewModelAsync();
        var failed = await model.UploadIdAsync(UploadBody.Of(IfcText.Unreadable()));
        var next = await model.UploadIdAsync(UploadBody.Small);

        var version = await model.WaitForEndAsync(failed, OneTry);

        ServerMessage.Of(version, Server.App);
        (await model.WaitForEndAsync(next)).GetProperty("status").GetString().Should().Be("Parsed");
        await ExpectLogAsync(failed);
    }

    [Theory, Trait("Rule", "A5.5"), Trait("Rule", "A5.9")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A5_5_Missing_file_fails_at_the_first_try_and_the_next_version_is_read(bool isFolderMissingToo)
    {
        var (front, model) = (await Server.NewModelAsync(), await Server.NewModelAsync());
        await UploadAndStopAsync(front, MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);
        var file = MarkedFile.Of(await Gate.NewMarkAsync()).Body;
        var failed = await model.UploadIdAsync(file);
        var path = StoredVersionFile.PathOf(Server.App, file.Content);
        File.Delete(path);
        var folder = Path.GetDirectoryName(path)!;
        // The storage folder itself stays, so this is a lost file and no outage.
        if (isFolderMissingToo && folder != Server.App.StoragePath && !Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
        var next = await model.UploadIdAsync(UploadBody.Small);
        await Gate.OpenAsync();

        var version = await model.WaitForEndAsync(failed, OneTry);

        ServerMessage.Of(version, Server.App);
        (await model.WaitForEndAsync(next)).GetProperty("status").GetString().Should().Be("Parsed");
        await ExpectLogAsync(failed);
    }

    [Fact, Trait("Rule", "A5.9")]
    public async Task A5_9_Text_of_the_database_is_not_in_the_message()
    {
        var model = await Server.NewModelAsync();
        var mark = await Gate.NewMarkAsync(MarkKind.Fail);
        await Gate.CloseAsync();
        var versionId = await model.UploadIdAsync(MarkedFile.Of(mark).Body);

        // Whether the server tries again when the database refuses a row is not in the contract.
        var time = Stopwatch.StartNew();
        while (await model.StatusAsync(versionId) != "Failed" && time.Elapsed < OneTry) await Task.Delay(50);
        (await Gate.CountAsync(mark)).Should().BePositive("setup: the database refused the row");
        var message = (await model.ReadVersionAsync(versionId)).GetProperty("parseErrorMessage").GetString();
        await Gate.OpenAsync();
        var version = await model.WaitForEndAsync(versionId, TimeSpan.FromSeconds(60));

        ServerMessage.ExpectNoDetails(message ?? "", Server.App);
        if (version.GetProperty("status").GetString() == "Failed") ServerMessage.Of(version, Server.App);
        await ReadAnotherVersionAsync(model);
    }

    [Fact, Trait("Rule", "A5.1"), Trait("Rule", "A5.14"), Trait("Rule", "A5.5")]
    public async Task A5_1_Parts_in_a_circle_do_not_stop_the_reading()
    {
        var model = await Server.NewModelAsync();
        var file = new IfcFile();
        var walls = Enumerable.Range(0, 3).Select(_ => file.Element(IfcFile.NewGlobalId())).ToArray();
        file.Aggregate(walls[0], walls[1]);
        file.Aggregate(walls[1], walls[0]);
        file.Aggregate(walls[2], walls[2]);

        var version = await model.WaitForEndAsync(await model.UploadIdAsync(file.Body));

        // Such a file is wrong, so both ends are possible. A server that never comes back is not.
        if (version.GetProperty("status").GetString() == "Failed") ServerMessage.Of(version, Server.App);
        await ReadAnotherVersionAsync(model);
    }

    private async Task ExpectLogAsync(Guid versionId)
    {
        var time = Stopwatch.StartNew();
        while (!Server.Output.Contains(versionId.ToString(), StringComparison.OrdinalIgnoreCase) && time.Elapsed < TimeSpan.FromSeconds(5))
            await Task.Delay(20);
        Server.Output.Should().ContainEquivalentOf(versionId.ToString(), "the details go to the log, and somebody must find the version there");
    }
}
