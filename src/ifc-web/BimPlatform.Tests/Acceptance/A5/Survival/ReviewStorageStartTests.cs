using System.Diagnostics;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rule 6 when the server is started again while the storage folder, for example a network drive, is away.</summary>
[Collection(RestartCollection.Name)]
public sealed class ReviewStorageStartTests(ReadingServer server) : SurvivalTest(server)
{
    private static readonly TimeSpan Look = TimeSpan.FromSeconds(6);

    [Fact, Trait("Rule", "A5.6"), Trait("Rule", "A5.2")]
    public async Task A5_6_Second_start_while_the_storage_is_away_does_not_make_the_version_fail()
    {
        var model = await Server.NewModelAsync();
        var versionId = await UploadAndStopAsync(model, MarkedFile.Of(await Gate.NewMarkAsync(MarkKind.Stop)).Body);
        await Server.KillAsync();
        var (storage, away) = (Server.App.StoragePath, Server.App.StoragePath + ".away");
        Directory.Move(storage, away);

        try
        {
            // Nobody but the server makes the folder that is there at the second start, and it is empty.
            for (var start = 1; start <= 2; start++)
            {
                Server.StartInMemory();
                var time = Stopwatch.StartNew();
                while (time.Elapsed < Look)
                {
                    (await Server.Again(model).StatusAsync(versionId)).Should().NotBe("Failed", "the storage is only away (start {0})", start);
                    await Task.Delay(100);
                }
                await Server.StopAsync();
            }
        }
        finally
        {
            await Server.StopAsync();
            if (Directory.Exists(storage)) Directory.Delete(storage, recursive: true);
            Directory.Move(away, storage);
        }
        await Server.StartAsync();

        (await Server.Again(model).WaitForEndAsync(versionId)).GetProperty("status").GetString().Should().Be("Parsed", "the storage is back");
    }
}
