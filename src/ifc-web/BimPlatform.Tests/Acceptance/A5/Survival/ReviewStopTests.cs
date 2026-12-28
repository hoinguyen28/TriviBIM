using System.Net;
using System.Net.Http.Headers;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rule 3: a normal stop does not count, also when somebody downloads a file at that moment.</summary>
[Collection(SurvivalCollection.Name)]
public sealed class ReviewStopTests(ReadingServer server) : SurvivalTest(server)
{
    private const int LargeFile = 40_000_000;

    [Theory, Trait("Rule", "A5.3")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A5_3_Normal_stop_does_not_count_as_a_kill(bool hasOpenDownload)
    {
        var model = await Server.NewModelAsync();
        var large = await model.UploadAndReadAsync(UploadBody.Of(IfcText.OfSize(LargeFile)));
        var versionId = await UploadAndStopAsync(model, MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);
        await Server.KillAsync();
        await Gate.CloseAsync();
        await Server.StartAsync();
        await Gate.WaitUntilStoppedAsync();
        var token = Server.Again(model).Caller.Client.DefaultRequestHeaders.GetValues("Authorization").Single();
        await Server.KillAsync();

        await Gate.CloseAsync();
        await using (var stoppable = await ReviewStoppableServer.StartAsync(Server.App))
        {
            await Gate.WaitUntilStoppedAsync();
            using var client = new HttpClient { BaseAddress = stoppable.Address };
            client.DefaultRequestHeaders.Authorization = AuthenticationHeaderValue.Parse(token);
            // The client does not read on, as one with a slow connection.
            using var download = hasOpenDownload
                ? await client.GetAsync(model.PathOf(large, "/download"), HttpCompletionOption.ResponseHeadersRead)
                : null;
            if (download is not null) download.StatusCode.Should().Be(HttpStatusCode.OK, "setup: the download runs");
            await stoppable.StopAsync();
        }
        await Gate.LetDatabaseFinishAsync();
        await Server.StartAsync();

        (await Server.Again(model).WaitForEndAsync(versionId)).GetProperty("status").GetString().Should().Be("Parsed", "it was killed only twice");
    }

    // When a machine goes down, the database often ends before the server.
    [Fact, Trait("Rule", "A5.3"), Trait("Rule", "A5.6")]
    public async Task A5_3_Normal_stop_does_not_count_as_a_kill_when_the_database_is_already_away()
    {
        var model = await Server.NewModelAsync();
        var database = new Database(Server.App.ConnectionString);
        var versionId = await UploadAndStopAsync(model, MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);
        await Server.KillAsync();
        await Gate.CloseAsync();
        await Server.StartAsync();
        await Gate.WaitUntilStoppedAsync();
        await Server.KillAsync();

        await Gate.CloseAsync();
        Server.StartInMemory();
        await Gate.WaitUntilStoppedAsync();
        await database.BlockConnectionsAsync();
        try
        {
            await Server.StopAsync();
        }
        finally
        {
            await database.AllowConnectionsAsync();
        }
        await Gate.LetDatabaseFinishAsync();
        await Server.StartAsync();

        (await Server.Again(model).WaitForEndAsync(versionId)).GetProperty("status").GetString().Should().Be("Parsed", "it was killed only twice");
    }
}
