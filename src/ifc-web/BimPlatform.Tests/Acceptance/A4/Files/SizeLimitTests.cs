using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Files;

/// <summary>Rule 16 with a small limit. A file over the usual limits of the web server is in the tests of the real server.</summary>
public sealed class SizeLimitTests(LimitedServer server) : IClassFixture<LimitedServer>
{
    [Fact, Trait("Rule", "A4.16")]
    public async Task A4_16_File_of_exactly_the_limit_is_accepted_whatever_the_rest_of_the_form_needs()
    {
        var model = await server.NewModelAsync();
        var body = UploadBody.Of(IfcText.OfSize(LimitedServer.Limit)) with
        {
            FileName = new string('n', 496) + ".ifc", Note = new string('n', 1000),
        };

        var version = await model.UploadAsync(body);

        version.GetProperty("sizeInBytes").GetInt64().Should().Be(LimitedServer.Limit);
        (await model.DownloadAsync(version.GetProperty("id").GetGuid())).Has(body.Content).Should().BeTrue();
    }

    [Theory, Trait("Rule", "A4.16"), Trait("Rule", "A4.10"), Trait("Rule", "A4.18")]
    [InlineData(LimitedServer.Limit + 1)]
    [InlineData(1_000_000)]
    public async Task A4_16_Larger_file_is_413_and_stores_nothing(int size)
    {
        var model = await server.NewModelAsync();
        var files = StoredFiles.Remember(server.App);

        (await model.TryUploadAsync(UploadBody.Of(IfcText.OfSize(size)))).ExpectProblem(HttpStatusCode.RequestEntityTooLarge, "over the limit");

        (await model.ListVersionsAsync()).Should().BeEmpty();
        await files.ExpectNothingNewAsync("refused");
        (await model.UploadAsync(UploadBody.Small)).GetProperty("number").GetInt32().Should().Be(1);
    }
}
