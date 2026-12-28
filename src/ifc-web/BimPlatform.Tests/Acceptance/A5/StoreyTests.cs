using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rule 14.</summary>
[Collection(A5Collection.Name)]
public sealed class StoreyTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A5.14")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A5_14_Storey_comes_from_the_containment_the_room_or_the_whole(bool relationsComeFirst)
    {
        var file = new IfcFile { IsReversed = relationsComeFirst };
        var ids = new Dictionary<string, string>();
        var building = file.Building();
        var (level1, level2) = (file.Storey("Level 1"), file.Storey("Level 2"));
        file.Aggregate(building, level1, level2);

        var (room, orphanRoom) = (Room("room"), Room("room of the building"));
        file.Aggregate(level2, room);
        file.Aggregate(building, orphanRoom);
        file.Contain(level1, Element("contained"));
        file.Contain(room, Element("in the room"));
        file.Contain(orphanRoom, Element("in the room of the building"));
        file.Contain(building, Element("in the building"));
        Element("nowhere");

        var whole = Element("whole");
        file.Contain(level1, whole);
        var part = Element("part");
        file.Aggregate(whole, part, Element("second part"));
        var deepPart = Element("part of the part");
        file.Aggregate(part, deepPart);
        var wholeInRoom = Element("whole in the room");
        file.Contain(room, wholeInRoom);
        file.Aggregate(wholeInRoom, Element("part in the room"));
        file.Aggregate(Element("whole nowhere"), Element("part nowhere"));

        var opening = file.Element(NewId("opening"), "IFCOPENINGELEMENT", "opening");
        file.Add($"IFCRELVOIDSELEMENT('{IfcFile.NewGlobalId()}',$,$,$,#{whole},#{opening})");
        file.Add($"IFCRELNESTS('{IfcFile.NewGlobalId()}',$,$,$,#{whole},(#{Element("nested")}))");

        var content = await VersionContent.ReadAsync(server, file);

        (await content.ListAsync()).ToDictionary(i => i.GetProperty("name").GetString()!, i => i.GetProperty("storeyName").GetString())
            .Should().BeEquivalentTo(new Dictionary<string, string?>
            {
                ["contained"] = "Level 1", ["room"] = "Level 2", ["in the room"] = "Level 2",
                ["whole"] = "Level 1", ["part"] = "Level 1", ["second part"] = "Level 1", ["part of the part"] = "Level 1",
                ["whole in the room"] = "Level 2", ["part in the room"] = "Level 2",
                ["room of the building"] = null, ["in the room of the building"] = null, ["in the building"] = null, ["nowhere"] = null,
                ["whole nowhere"] = null, ["part nowhere"] = null, ["opening"] = null, ["nested"] = null,
            });
        (await content.DetailAsync(ids["part of the part"])).GetProperty("storeyName").GetString().Should().Be("Level 1");
        (await content.PageAsync("storey=Level%202")).GetProperty("totalCount").GetInt32().Should().Be(4);

        int Element(string name) => file.Element(NewId(name), name: name);
        int Room(string name) => file.Space(NewId(name), name);
        string NewId(string name) => ids[name] = IfcFile.NewGlobalId();
    }

    [Fact, Trait("Rule", "A5.14")]
    public async Task A5_14_Part_at_any_depth_is_on_the_storey_of_the_outermost_whole()
    {
        const int depth = 60;
        var file = new IfcFile();
        var outermost = file.Element(IfcFile.NewGlobalId(), name: "0");
        var whole = outermost;
        for (var i = 1; i <= depth; i++)
        {
            var part = file.Element(IfcFile.NewGlobalId(), name: i.ToString());
            file.Aggregate(whole, part);
            whole = part;
        }
        file.Contain(file.Storey("Level 1"), outermost);

        var content = await VersionContent.ReadAsync(server, file);

        (await content.ListAsync()).Select(i => i.GetProperty("storeyName").GetString()).Should().HaveCount(depth + 1).And.OnlyContain(s => s == "Level 1");
    }
}
