using System.Text.Json;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rules 12 and 13.</summary>
[Collection(A5Collection.Name)]
public sealed class TagTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A5.12")]
    [InlineData("352514", "352514")]
    [InlineData(" 0012 ", " 0012 ")]
    [InlineData("", "")]
    [InlineData(null, null)]
    public async Task A5_12_Tag_is_the_one_of_the_file(string? tag, string? expected)
    {
        var globalId = IfcFile.NewGlobalId();
        var file = new IfcFile();
        file.Element(globalId, tag: tag);

        var content = await VersionContent.ReadAsync(server, file);

        foreach (var answer in new[] { await content.ItemAsync(globalId), await content.DetailAsync(globalId) })
        {
            answer.Text("tag").Should().Be(expected);
            answer.Text("longName").Should().BeNull("it is not a room");
        }
    }

    [Theory, Trait("Rule", "A5.12")]
    [InlineData("Living room", "Living room")]
    [InlineData(null, null)]
    public async Task A5_12_Room_has_a_long_name_and_no_tag(string? longName, string? expected)
    {
        var globalId = IfcFile.NewGlobalId();
        var file = new IfcFile();
        file.Space(globalId, "101", longName);

        var content = await VersionContent.ReadAsync(server, file);

        foreach (var answer in new[] { await content.ItemAsync(globalId), await content.DetailAsync(globalId) })
        {
            answer.Text("longName").Should().Be(expected);
            answer.GetProperty("name").GetString().Should().Be("101");
            answer.Text("tag").Should().BeNull("rooms have none");
        }
    }

    [Theory, Trait("Rule", "A5.13"), Trait("Rule", "A5.12")]
    [InlineData("tag=77", "wall 1", "wall 2", "door")]
    [InlineData("tag=77&type=Wall", "wall 1", "wall 2")]
    [InlineData("tag=77&storey=Level%201", "wall 1")]
    [InlineData("tag=77&search=wall%202", "wall 2")]
    [InlineData("tag=77&type=Door&storey=Level%201")]
    [InlineData("tag=7")]
    [InlineData("tag=770", "longer")]
    [InlineData("tag=%25")]
    [InlineData("tag=7_")]
    [InlineData("tag=AB-1", "upper case")]
    [InlineData("tag=ab-1", "lower case")]
    [InlineData("tag=Ab-1")]
    [InlineData("tag=a%2Bb%20%26c", "signs")]
    [InlineData("tag=Room")]
    public async Task A5_13_Tag_finds_exactly_the_elements_with_this_tag(string query, params string[] expected)
    {
        var content = await VersionContent.ReadAsync(server, FileWithTags());

        var answer = await content.PageAsync(query);

        answer.GetProperty("totalCount").GetInt32().Should().Be(expected.Length);
        answer.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").GetString()).Should().BeEquivalentTo(expected);
    }

    [Fact, Trait("Rule", "A5.13")]
    public async Task A5_13_Tag_works_with_paging()
    {
        var content = await VersionContent.ReadAsync(server, FileWithTags());
        var names = new List<string?>();

        for (var page = 1; page <= 3; page++)
        {
            var answer = await content.PageAsync($"tag=77&page={page}&pageSize=1");
            answer.GetProperty("totalCount").GetInt32().Should().Be(3);
            answer.GetProperty("totalPages").GetInt32().Should().Be(3);
            names.Add(answer.GetProperty("items").EnumerateArray().Single().GetProperty("name").GetString());
        }

        names.Should().BeEquivalentTo("wall 1", "wall 2", "door");
    }

    private static IfcFile FileWithTags()
    {
        var file = new IfcFile();
        var first = Element("wall 1", "77");
        Element("wall 2", "77");
        file.Element(IfcFile.NewGlobalId(), "IFCDOOR", "door", "77", more: ",$,$,$,$,$");
        Element("longer", "770");
        Element("upper case", "AB-1");
        Element("lower case", "ab-1");
        Element("signs", "a+b &c");
        Element("none", null);
        file.Space(IfcFile.NewGlobalId(), "room", "Room");
        file.Contain(file.Storey("Level 1"), first);
        return file;

        int Element(string name, string? tag) => file.Element(IfcFile.NewGlobalId(), name: name, tag: tag);
    }
}
