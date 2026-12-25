using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The query values and the paging of the element list.</summary>
[Collection(A3Collection.Name)]
public sealed class ReviewElementListTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.16")]
    [InlineData("type=NoSuchType")]
    [InlineData("page=0")]
    [InlineData("page=-1")]
    [InlineData("page=2147483647")]
    [InlineData("pageSize=-1")]
    [InlineData("search=%00")]
    [InlineData("storey=nul%00")]
    [InlineData("globalId=nul%004567890123456789012")]
    [InlineData("globalId=short")]
    [InlineData("page=abc")]
    public async Task A3_16_Wrong_query_value_is_no_server_error(string query)
    {
        var house = await server.HouseAsync();
        var manager = (await server.CastAsync()).ManagerSession;

        var response = await manager.GetAsync(house.Fill(AccessMatrix.Project + "/models/{modelId}/versions/{versionId}/content/elements?" + query));

        ((int)response.Status).Should().BeLessThan(500, "{0}", response);
    }

    [Fact, Trait("Rule", "A3.16")]
    public async Task A3_16_Pages_together_show_every_element_once()
    {
        const int count = 300;
        var model = await server.NewModelAsync();
        var versionId = await model.UploadAndReadAsync(UploadBody.Of(IfcText.WithWalls(count)));

        var ids = new List<Guid>();
        for (var page = 1; page <= count / 50; page++)
            ids.AddRange((await model.TryReadVersionAsync(versionId, $"/content/elements?page={page}&pageSize=50"))
                .Expect(HttpStatusCode.OK, "read a page").Json.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("id").GetGuid()));

        ids.Should().HaveCount(count);
        ids.Distinct().Should().HaveCount(count, "an element on two pages means that another one is on none");
    }
}
