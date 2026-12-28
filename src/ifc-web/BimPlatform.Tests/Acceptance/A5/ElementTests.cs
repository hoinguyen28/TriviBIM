using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rules 10, 11 and 15: which instances of the file are elements.</summary>
[Collection(A5Collection.Name)]
public sealed class ElementTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A5.10")]
    public async Task A5_10_All_subtypes_of_elements_and_the_rooms_count_and_nothing_else()
    {
        var file = new IfcFile();
        file.Project();
        file.Building();
        file.Storey("Level 1");
        var expected = new Dictionary<string, string>();
        foreach (var (type, more) in new[]
                 {
                     ("IFCWALLSTANDARDCASE", ",$"), ("IFCBUILDINGELEMENTPROXY", ",$"), ("IFCELEMENTASSEMBLY", ",$,$"), ("IFCPIPESEGMENT", ",$"),
                     ("IFCFLOWTERMINAL", ""), ("IFCOPENINGELEMENT", ",$"), ("IFCVIRTUALELEMENT", ""), ("IFCGEOGRAPHICELEMENT", ",$"),
                     ("IFCTRANSPORTELEMENT", ",$"), ("IFCMECHANICALFASTENER", ",$,$,$"), ("IFCCIVILELEMENT", ""), ("IFCDOOR", ",$,$,$,$,$"),
                 })
        {
            var globalId = IfcFile.NewGlobalId();
            file.Element(globalId, type, more: more);
            expected.Add(globalId, type);
        }
        var room = IfcFile.NewGlobalId();
        file.Space(room);
        expected.Add(room, "IFCSPACE");
        file.Add($"IFCWALLTYPE('{IfcFile.NewGlobalId()}',$,'Type',$,$,$,$,'1',$,.STANDARD.)");
        file.Add($"IFCANNOTATION('{IfcFile.NewGlobalId()}',$,'Note',$,$,$,$)");
        file.Add($"IFCZONE('{IfcFile.NewGlobalId()}',$,'Zone',$,$,$)");
        file.Add($"IFCGROUP('{IfcFile.NewGlobalId()}',$,'Group',$,$)");
        file.Add($"IFCSPATIALZONE('{IfcFile.NewGlobalId()}',$,'Zone',$,$,$,$,$,$)");

        var content = await VersionContent.ReadAsync(server, file);

        (await content.ListAsync()).ToDictionary(i => i.GetProperty("globalId").GetString()!, i => i.GetProperty("ifcType").GetString()!)
            .Should().BeEquivalentTo(expected);
        (await content.InfoAsync()).GetProperty("elementCount").GetInt32().Should().Be(expected.Count);
    }

    [Theory, Trait("Rule", "A5.10")]
    [InlineData("type=Space", true, false)]
    [InlineData("type=space", true, false)]
    [InlineData("type=Wall", false, true)]
    [InlineData("search=Kitchen%207", true, false)]
    [InlineData("storey=Level%201", true, false)]
    [InlineData("type=Space&storey=Level%201&search=Kitchen", true, false)]
    [InlineData("type=Space&storey=Level%202", false, false)]
    [InlineData("type=Space&page=2&pageSize=1", false, false)]
    public async Task A5_10_Rooms_are_found_by_the_filters(string query, bool findsRoom, bool findsWall)
    {
        var file = new IfcFile();
        var (room, wall) = (IfcFile.NewGlobalId(), IfcFile.NewGlobalId());
        file.Aggregate(file.Storey("Level 1"), file.Space(room, "Kitchen 7"));
        file.Element(wall);
        var content = await VersionContent.ReadAsync(server, file);

        var found = await content.FindIdsAsync(query);

        found.Should().BeEquivalentTo(new[] { findsRoom ? room : null, findsWall ? wall : null }.OfType<string>());
        var item = await content.ItemAsync(room);
        foreach (var answer in new[] { item, await content.DetailAsync(room) })
        {
            answer.GetProperty("elementType").GetString().Should().Be("Space");
            answer.GetProperty("ifcType").GetString().Should().Be("IFCSPACE");
        }
    }

    [Fact, Trait("Rule", "A5.11")]
    public async Task A5_11_Instance_whose_GlobalId_has_not_22_characters_is_left_out()
    {
        var right = IfcFile.NewGlobalId();
        var file = new IfcFile();
        foreach (var globalId in new[] { "", right[..21], right + "x", right[..5], right })
            file.Element(globalId);
        file.Space(right[..21] + "xy");
        file.Add("IFCWALL($,$,'Wall',$,$,$,$,$,$)");
        // The rule asks only for the length.
        var unusual = "-" + right[1..];
        file.Element(unusual);

        var content = await VersionContent.ReadAsync(server, file);

        (await content.FindIdsAsync("")).Should().BeEquivalentTo(right, unusual);
        (await content.InfoAsync()).GetProperty("elementCount").GetInt32().Should().Be(2);
    }

    [Theory, Trait("Rule", "A5.11")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A5_11_First_instance_in_the_file_counts_when_a_GlobalId_is_repeated(bool firstIsRoom)
    {
        var globalId = IfcFile.NewGlobalId();
        var file = new IfcFile();
        // The first one in the file has the highest number, so the order of the numbers does not help.
        var first = file.AddAs(900, firstIsRoom
            ? $"IFCSPACE('{globalId}',$,'First',$,$,$,$,'Room',.ELEMENT.,.INTERNAL.,$)" : IfcFile.ElementText(globalId, "IFCDOOR", "First", "1", more: ",$,$,$,$,$"));
        var second = file.AddAs(20, IfcFile.ElementText(globalId, name: "Second", tag: "2"));
        var third = file.AddAs(10, $"IFCSPACE('{globalId}',$,'Third',$,$,$,$,'Room 3',.ELEMENT.,.INTERNAL.,$)");
        file.Set(first, "Set", file.Property("Which", "IFCLABEL('first')"));
        file.Set(second, "Set", file.Property("Which", "IFCLABEL('second')"));
        file.Set(third, "Other", file.Property("Which", "IFCLABEL('third')"));
        file.Contain(file.Storey("Level 2"), second);

        var content = await VersionContent.ReadAsync(server, file);

        (await content.InfoAsync()).GetProperty("elementCount").GetInt32().Should().Be(1);
        var element = (await content.ListAsync()).Should().ContainSingle().Subject;
        element.GetProperty("name").GetString().Should().Be("First");
        element.GetProperty("ifcType").GetString().Should().Be(firstIsRoom ? "IFCSPACE" : "IFCDOOR");
        element.Text("tag").Should().Be(firstIsRoom ? null : "1");
        element.Text("longName").Should().Be(firstIsRoom ? "Room" : null);
        element.GetProperty("storeyName").GetString().Should().BeNull("only the second one is on a storey");
        (await content.PropertiesAsync(globalId)).Should().ContainSingle().Which.Value.Should().Be("first");
    }

    [Fact, Trait("Rule", "A5.15"), Trait("Rule", "A5.11")]
    public async Task A5_15_GlobalId_finds_one_element_or_none_and_respects_the_case()
    {
        var lower = "aaaa" + IfcFile.NewGlobalId()[4..];
        var upper = "AAAA" + lower[4..];
        var file = new IfcFile();
        file.Element(lower, name: "lower");
        file.Element(upper, name: "upper");
        var content = await VersionContent.ReadAsync(server, file);

        await ExpectAsync(lower, "lower");
        await ExpectAsync(upper, "upper");
        await ExpectAsync("aAaA" + lower[4..], null);
        await ExpectAsync(IfcFile.NewGlobalId(), null);

        async Task ExpectAsync(string globalId, string? name)
        {
            var answer = await content.PageAsync("globalId=" + globalId);
            answer.GetProperty("totalCount").GetInt32().Should().Be(name is null ? 0 : 1);
            answer.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").GetString())
                .Should().Equal(name is null ? [] : [name]);
        }
    }
}
