using System.Diagnostics;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.RealServer;

/// <summary>Rule 18: the client or the server ends in the middle of an upload.</summary>
[Collection(RealServerCollection.Name)]
public sealed class InterruptedUploadTests(RealServerFixture server)
{
    private const int FileSize = 16_000_000;

    [Theory, Trait("Rule", "A4.18"), Trait("Rule", "A4.10")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A4_18_Connection_that_ends_during_the_upload_leaves_nothing(bool reset)
    {
        var model = await server.NewModelAsync();
        var files = StoredFiles.Remember(server.App);

        using (var upload = await PartialUpload.SendHalfAsync(server, model, FileSize))
        {
            await WaitForFileAsync(files);
            if (reset) upload.Reset();
        }

        await files.ExpectNothingNewAsync("the connection ended");
        (await model.ListVersionsAsync()).Should().BeEmpty();
        (await model.UploadAsync(UploadBody.Small)).GetProperty("number").GetInt32().Should().Be(1);
    }

    [Fact, Trait("Rule", "A4.18"), Trait("Rule", "A4.10")]
    public async Task A4_18_Killed_server_removes_the_rest_of_the_upload_after_the_next_start_and_keeps_complete_versions()
    {
        var before = await server.NewModelAsync();
        var body = UploadBody.House;
        var kept = await before.UploadAndReadAsync(body);
        await before.DeleteVersionAsync(await before.UploadAndReadAsync(UploadBody.Small));
        var files = StoredFiles.Remember(server.App);
        using var upload = await PartialUpload.SendHalfAsync(server, before, FileSize);
        await WaitForFileAsync(files);

        await server.KillAndStartAsync();

        await files.ExpectNothingNewAsync("the server was killed during the upload");
        var after = new ModelClient(server.NewCaller(), before.ProjectId, before.Id);
        (await after.ListNumbersAsync()).Should().Equal(1);
        (await after.DownloadAsync(kept)).Has(body.Content).Should().BeTrue();
        (await after.ReadVersionAsync(kept)).GetProperty("status").GetString().Should().Be("Parsed");
        (await after.UploadAsync(UploadBody.Small)).GetProperty("number").GetInt32().Should().Be(3, "number 2 was used before the restart");
    }

    // A server may keep the file elsewhere until it is complete, so a missing file is no error.
    private static async Task WaitForFileAsync(StoredFiles files)
    {
        var time = Stopwatch.StartNew();
        while (files.New.Count == 0 && time.Elapsed < TimeSpan.FromSeconds(2))
            await Task.Delay(20);
    }
}
