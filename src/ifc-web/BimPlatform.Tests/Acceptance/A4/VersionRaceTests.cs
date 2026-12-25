using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>Rules 10 and 17 for uploads at the same moment, free and with <see cref="HeldWrites"/>.</summary>
[Collection(A4Collection.Name)]
public sealed class VersionRaceTests(ProjectServer server)
{
    private const int Uploads = 5;

    [Theory, Trait("Rule", "A4.10")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A4_10_Different_uploads_at_once_get_different_numbers_without_gaps(bool holdWrites)
    {
        for (var round = 0; round < (holdWrites ? 1 : 3); round++)
        {
            var (model, seed) = await NewModelAsync();
            var bodies = Enumerable.Range(0, Uploads).Select(_ => UploadBody.Small).ToList();

            var responses = await RunAsync(holdWrites, seed, bodies.Select(b => (Func<Task<ApiResponse>>)(() => model.TryUploadAsync(b))));

            foreach (var response in responses) response.Expect(HttpStatusCode.Created, "every upload is different");
            (await model.ListNumbersAsync()).Should().Equal(Enumerable.Range(1, Uploads + 1).Reverse());
            for (var i = 0; i < Uploads; i++)
                (await model.DownloadAsync(responses[i].Json.GetProperty("id").GetGuid())).Has(bodies[i].Content).Should().BeTrue();
        }
    }

    [Theory, Trait("Rule", "A4.17"), Trait("Rule", "A4.10"), Trait("Rule", "A4.18")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A4_17_Of_equal_uploads_at_once_one_is_accepted(bool holdWrites)
    {
        for (var round = 0; round < (holdWrites ? 1 : 3); round++)
        {
            var (model, seed) = await NewModelAsync();
            var files = StoredFiles.Remember(server.App);
            var body = UploadBody.Small;

            var responses = await RunAsync(holdWrites, seed,
                Enumerable.Range(0, Uploads).Select(_ => (Func<Task<ApiResponse>>)(() => model.TryUploadAsync(body))));

            var accepted = responses.Where(r => r.Status == HttpStatusCode.Created).ToList();
            accepted.Should().HaveCount(1, "{0}", string.Join(" | ", responses.Select(r => r.ToString())));
            foreach (var response in responses.Except(accepted)) response.ExpectProblem(HttpStatusCode.Conflict, "the same content");
            (await model.ListNumbersAsync()).Should().Equal(2, 1);
            (await model.UploadAsync(UploadBody.Small)).GetProperty("number").GetInt32().Should().Be(3, "a refused upload uses no number");

            foreach (var version in (await model.ListVersionsAsync()).Take(2))
                await model.DeleteVersionAsync(version.GetProperty("id").GetGuid());
            await files.ExpectNothingNewAsync("the accepted versions are deleted, and the refused ones left nothing");
        }
    }

    private async Task<(ModelClient Model, Guid Seed)> NewModelAsync()
    {
        var model = await server.NewModelAsync();
        return (model, await model.UploadAndReadAsync(UploadBody.Small));
    }

    // The id of an existing version finds the table of the versions, whatever it is called.
    private Task<ApiResponse[]> RunAsync(bool holdWrites, Guid seed, IEnumerable<Func<Task<ApiResponse>>> requests) => holdWrites
        ? HeldWrites.RunAsync(server.App, seed.ToString(), requests.ToArray())
        : Task.WhenAll(requests.Select(r => r()));
}
