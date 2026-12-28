using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rule 13 for tags of which nothing is visible: the clarification of rule 12 makes the empty one a real tag.</summary>
[Collection(A5Collection.Name)]
public sealed class ReviewEmptyTagTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A5.13"), Trait("Rule", "A5.12")]
    [InlineData("tag=", "")]
    [InlineData("tag=%20", " ")]
    public async Task A5_13_Empty_tag_finds_only_the_elements_with_this_tag(string query, string tag)
    {
        var file = new IfcFile();
        file.Element(IfcFile.NewGlobalId(), name: "searched", tag: tag);
        file.Element(IfcFile.NewGlobalId(), name: "tagged", tag: "352514");
        file.Element(IfcFile.NewGlobalId(), name: "without a tag");

        var answer = await (await VersionContent.ReadAsync(server, file)).PageAsync(query);

        answer.GetProperty("items").EnumerateArray().Select(i => i.GetProperty("name").GetString()).Should().Equal("searched");
    }
}
