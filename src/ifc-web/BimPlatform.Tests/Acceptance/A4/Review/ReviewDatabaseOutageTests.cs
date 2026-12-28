using System.Diagnostics;
using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Acceptance.A4.Running;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>Rule 18 when the database goes away during an upload and comes back while the server runs.</summary>
public sealed class ReviewDatabaseOutageTests(ProjectServer server) : IClassFixture<ProjectServer>
{
    // Longer than any pause of the clean-up.
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(90);

    [Fact, Trait("Rule", "A4.18")]
    public async Task A4_18_Upload_that_failed_because_the_database_was_away_leaves_no_file()
    {
        var model = await server.NewModelAsync();
        var files = StoredFiles.Remember(server.App);
        var database = new Database(server.App.ConnectionString);
        var content = await PausedContent.CreateAsync(UploadBody.Of(IfcText.OfSize(4_000_000)).ToHttpContent());
        using var request = new HttpRequestMessage(HttpMethod.Post, model.PathOf("/versions")) { Content = content };
        request.Headers.Add("X-CSRF", "1");
        var upload = model.Caller.Client.SendAsync(request);
        await Task.WhenAny(content.FirstHalfIsSent, upload).WaitAsync(TimeSpan.FromSeconds(10));

        await database.BlockConnectionsAsync();
        try
        {
            content.Continue();
            using var response = await upload;
            ((int)response.StatusCode).Should().BeGreaterThanOrEqualTo(500, "setup: the upload cannot succeed without the database");
        }
        finally
        {
            await database.AllowConnectionsAsync();
        }

        await WaitUntilHealthyAsync(model.Caller);
        (await model.ListVersionsAsync()).Should().BeEmpty();
        await files.ExpectNothingNewAsync("the upload failed and the database is back", Limit);
    }

    private static async Task WaitUntilHealthyAsync(ApiCaller caller)
    {
        var time = Stopwatch.StartNew();
        while ((await caller.GetAsync("/health")).Status != HttpStatusCode.OK && time.Elapsed < TimeSpan.FromSeconds(15))
            await Task.Delay(100);
    }
}
