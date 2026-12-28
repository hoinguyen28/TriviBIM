using System.Diagnostics;
using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rule 6.</summary>
public sealed class OutageTests(OutageServer server) : IClassFixture<OutageServer>, IAsyncLifetime
{
    // The promise of the rule, with a little for the reading itself.
    private static readonly TimeSpan AfterReturn = TimeSpan.FromSeconds(65);
    private static readonly TimeSpan Away = TimeSpan.FromSeconds(3);

    private readonly Database _database = new(server.Projects.App.ConnectionString);
    private readonly ReadingGate _gate = server.Gate;

    public Task InitializeAsync() => _gate.OpenAsync();

    public Task DisposeAsync() => _gate.OpenAsync();

    [Fact, Trait("Rule", "A5.6"), Trait("Rule", "A5.3")]
    public async Task A5_6_Database_that_goes_away_again_and_again_does_not_make_the_version_fail()
    {
        var model = await server.Projects.NewModelAsync();
        await _gate.CloseAsync();
        var versionId = await model.UploadIdAsync(MarkedFile.Of(await _gate.NewMarkAsync(MarkKind.Stop)).Body);

        // More often than the three kills after which a version is given up.
        for (var outage = 1; outage <= 4; outage++)
        {
            await _gate.WaitUntilStoppedAsync(AfterReturn);
            await _database.BlockConnectionsAsync();
            try
            {
                await Task.Delay(outage == 1 ? Away : TimeSpan.FromMilliseconds(200));
            }
            finally
            {
                await _database.AllowConnectionsAsync();
            }
        }
        await _gate.WaitUntilStoppedAsync(AfterReturn);
        await _gate.OpenAsync();

        await ExpectParsedAsync(model, versionId);
    }

    [Fact, Trait("Rule", "A5.6")]
    public async Task A5_6_Connection_that_is_lost_for_a_moment_does_not_make_the_version_fail()
    {
        var model = await server.Projects.NewModelAsync();
        var mark = await _gate.NewMarkAsync(MarkKind.Stop);
        await _gate.CloseAsync();
        var versionId = await model.UploadIdAsync(MarkedFile.Of(mark).Body);
        await _gate.WaitUntilStoppedAsync();

        // The database is there again at once, so a server that gives up can also write that down.
        await _database.EndConnectionsAsync();
        await _gate.OpenAsync();

        await ExpectParsedAsync(model, versionId);
        (await _gate.CountAsync(mark)).Should().BeGreaterThan(1, "setup: the first reading was cut off");
    }

    [Fact, Trait("Rule", "A5.6")]
    public async Task A5_6_Storage_folder_that_is_away_does_not_make_the_version_fail()
    {
        var model = await server.Projects.NewModelAsync();
        await _gate.CloseAsync();
        var reading = await model.UploadIdAsync(MarkedFile.Of(await _gate.NewMarkAsync(MarkKind.Stop)).Body);
        await _gate.WaitUntilStoppedAsync();
        var waiting = await model.UploadIdAsync(UploadBody.Small);
        var (storage, away) = (server.Projects.App.StoragePath, server.Projects.App.StoragePath + ".away");

        // The database goes first: that ends the reading, so that no open file holds the folder.
        await _database.BlockConnectionsAsync();
        try
        {
            await MoveAsync(storage, away);
        }
        finally
        {
            await _database.AllowConnectionsAsync();
        }
        await _gate.OpenAsync();
        try
        {
            var time = Stopwatch.StartNew();
            while (time.Elapsed < 2 * Away)
            {
                foreach (var id in new[] { reading, waiting })
                    (await StatusAsync(model, id)).Should().NotBe("Failed", "the storage is only away");
                await Task.Delay(100);
            }
        }
        finally
        {
            if (Directory.Exists(storage)) Directory.Delete(storage, recursive: true);
            Directory.Move(away, storage);
        }

        await ExpectParsedAsync(model, reading);
        await ExpectParsedAsync(model, waiting);
    }

    private static async Task ExpectParsedAsync(ModelClient model, Guid versionId)
    {
        var time = Stopwatch.StartNew();
        while (await StatusAsync(model, versionId) is var status && status != "Parsed")
        {
            status.Should().NotBe("Failed", "the outage is no fault of the file");
            if (time.Elapsed > AfterReturn) throw new XunitException($"The version should be read 60 seconds after the return, but it is {status}.");
            await Task.Delay(50);
        }
        (await new VersionContent(model, versionId).InfoAsync()).GetProperty("elementCount").GetInt32().Should().BeLessThan(2);
    }

    /// <summary>Null while the server has not noticed yet that the database is back.</summary>
    private static async Task<string?> StatusAsync(ModelClient model, Guid versionId)
    {
        var response = await model.TryReadVersionAsync(versionId);
        return (int)response.Status >= 500 ? null : response.Expect(HttpStatusCode.OK, "read the version").Json.GetProperty("status").GetString();
    }

    private static async Task MoveAsync(string from, string to)
    {
        var time = Stopwatch.StartNew();
        while (true)
        {
            try
            {
                Directory.Move(from, to);
                return;
            }
            catch (IOException) when (time.Elapsed < TimeSpan.FromSeconds(20))
            {
                await Task.Delay(50);
            }
        }
    }
}
