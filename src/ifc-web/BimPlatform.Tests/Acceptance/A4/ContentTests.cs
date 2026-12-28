using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>
/// Rule 22. The expected values are what the server returned for this file at the addresses before A4, with the changes
/// of A5: the two rooms are elements, and they, what stands in them and the parts of the curtain wall are on a storey.
/// </summary>
[Collection(A4Collection.Name)]
public sealed class ContentTests(ProjectServer server)
{
    private const string Version = AccessMatrix.Project + "/models/{modelId}/versions/{versionId}";

    [Fact, Trait("Rule", "A4.22")]
    public async Task A4_22_Content_of_the_house()
    {
        var content = await GetAsync("/content");

        content.Json.GetProperty("schemaVersion").GetString().Should().Be("Ifc2X3");
        content.Json.GetProperty("projectName").GetString().Should().Be("0001");
        content.Json.GetProperty("siteName").GetString().Should().Be("Default");
        content.Json.GetProperty("buildingName").GetString().Should().Be("");
        content.Json.GetProperty("elementCount").GetInt32().Should().Be(50);
    }

    [Theory, Trait("Rule", "A4.22")]
    [InlineData("", 50, 50)]
    [InlineData("type=Wall", 5, 5)]
    [InlineData("type=wall", 5, 5)]
    [InlineData("type=Column&page=2&pageSize=1", 2, 1)]
    [InlineData("storey=Level%201", 46, 46)]
    [InlineData("search=Basic%20Wall", 5, 5)]
    [InlineData("search=352552", 2, 2)]
    [InlineData("search=NoSuchName", 0, 0)]
    [InlineData("type=Door&storey=Level%201&search=Flush", 1, 1)]
    [InlineData("globalId=2HnoFgOdXCnfEfyL9$pqIe", 1, 1)]
    [InlineData("page=2&pageSize=30", 50, 20)]
    public async Task A4_22_Element_list_understands_the_same_query_values(string query, int total, int items)
    {
        var list = (await GetAsync("/content/elements?" + query)).Json;

        list.EnumerateObject().Select(p => p.Name).Should()
            .BeEquivalentTo("items", "totalCount", "pageNumber", "pageSize", "totalPages", "hasNextPage", "hasPreviousPage");
        list.GetProperty("totalCount").GetInt32().Should().Be(total);
        list.GetProperty("items").GetArrayLength().Should().Be(items);
    }

    [Theory, Trait("Rule", "A4.22")]
    [InlineData("type=NoSuchType", "type")]
    [InlineData("page=0", "page")]
    [InlineData("pageSize=0", "pageSize")]
    public async Task A4_22_Wrong_query_value_is_still_422(string query, string field)
    {
        var house = await server.HouseAsync();

        (await (await server.CastAsync()).ManagerSession.GetAsync(house.Fill(Version + "/content/elements?" + query))).ExpectFieldError(field, query);
    }

    private async Task<ApiResponse> GetAsync(string tail)
    {
        var house = await server.HouseAsync();
        return (await (await server.CastAsync()).ManagerSession.GetAsync(house.Fill(Version + tail))).Expect(HttpStatusCode.OK, tail);
    }
}
