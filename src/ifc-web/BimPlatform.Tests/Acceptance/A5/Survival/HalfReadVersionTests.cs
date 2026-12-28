using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rule 7, and rule 9 for versions that did not fail.</summary>
[Collection(RestartCollection.Name)]
public sealed partial class HalfReadVersionTests(ReadingServer server) : SurvivalTest(server)
{
    [Theory, Trait("Rule", "A5.7"), Trait("Rule", "A5.1"), Trait("Rule", "A5.9")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A5_7_Nothing_of_a_half_read_version_is_visible(bool isAfterKill)
    {
        var (model, other) = (await Server.NewModelAsync(), await Server.NewModelAsync());
        var mark = await Gate.NewMarkAsync(MarkKind.Stop);
        var versionId = await UploadAndStopAsync(model, ManyWalls.With(mark, "late element").Body);
        if (isAfterKill)
        {
            await Server.KillAsync();
            await Gate.CloseAsync();
            await Server.StartAsync();
            await Gate.WaitUntilStoppedAsync();
            (model, other) = (Server.Again(model), Server.Again(other));
        }
        var waiting = await other.UploadIdAsync(UploadBody.Small);

        await ExpectNoContentAsync(model, versionId, "Parsing");
        await ExpectNoContentAsync(other, waiting, "Uploaded");
        // A server that stores in parts has rows by now that other connections see. Every id in them could be asked for.
        var ids = (await Gate.VisibleRowsAsync(ManyWalls.Name(mark))).Take(50).SelectMany(row => Ids().Matches(row).Select(m => m.Value)).Distinct();
        foreach (var id in ids)
            (await model.Caller.GetAsync(ProjectCalls.PathOf(model.ProjectId, "/elements/" + id))).ExpectProblem(HttpStatusCode.NotFound, "half read");

        await Gate.OpenAsync();
        var version = await model.WaitForEndAsync(versionId);
        version.GetProperty("status").GetString().Should().Be("Parsed");
        version.GetProperty("parseErrorMessage").ValueKind.Should().Be(JsonValueKind.Null);
        (await new VersionContent(model, versionId).InfoAsync()).GetProperty("elementCount").GetInt32().Should().Be(ManyWalls.Count);
    }

    private static async Task ExpectNoContentAsync(ModelClient model, Guid versionId, string status)
    {
        foreach (var tail in new[] { "/content", "/content/elements" })
            (await model.TryReadVersionAsync(versionId, tail)).ExpectProblem(HttpStatusCode.NotFound, status);
        var version = await model.ReadVersionAsync(versionId);
        version.GetProperty("status").GetString().Should().Be(status);
        version.GetProperty("parseErrorMessage").ValueKind.Should().Be(JsonValueKind.Null);
    }

    [GeneratedRegex("[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}")]
    private static partial Regex Ids();
}
