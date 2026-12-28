using System.Text;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rule 10 for files that are valid but written in an unusual way. A lost element is not even noticed: the version is Parsed.</summary>
[Collection(A5Collection.Name)]
public sealed class ReviewSyntaxTests(ProjectServer server)
{
    // ISO 10303-21 allows white space, line breaks and comments between all tokens, and any number of digits in a name.
    [Theory, Trait("Rule", "A5.10")]
    [InlineData("#1\n=")]
    [InlineData("#1/* wall */=")]
    [InlineData("#2147483648=")]
    [InlineData("#4294967298=")]
    public async Task A5_10_Element_is_found_however_its_instance_begins(string start)
    {
        var (unusual, usual) = (IfcFile.NewGlobalId(), IfcFile.NewGlobalId());
        var text = IfcText.Text(data: $"{start}{IfcFile.ElementText(unusual)};\n#2={IfcFile.ElementText(usual)};");

        var content = await VersionContent.ReadAsync(server, UploadBody.Of(Encoding.ASCII.GetBytes(text)));

        (await content.FindIdsAsync("")).Should().BeEquivalentTo([unusual, usual]);
    }

    [Fact, Trait("Rule", "A5.11")]
    public async Task A5_11_GlobalId_of_22_spaces_counts_because_only_the_length_matters()
    {
        var file = new IfcFile();
        file.Element(new string(' ', 22), name: "spaces");

        var content = await VersionContent.ReadAsync(server, file);

        (await content.InfoAsync()).GetProperty("elementCount").GetInt32().Should().Be(1);
    }
}
