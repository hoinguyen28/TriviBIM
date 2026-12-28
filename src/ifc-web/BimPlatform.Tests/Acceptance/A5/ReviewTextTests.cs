using System.Text;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rule 21 for texts that name the alphabet which <c>\S\</c> means (<c>\PA\</c> to <c>\PI\</c>, ISO 10303-21).</summary>
[Collection(A5Collection.Name)]
public sealed class ReviewTextTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A5.21")]
    [InlineData(@"\PB\Lazienka", "Lazienka")]
    [InlineData(@"\PB\\S\1 1", "ą 1")]
    [InlineData(@"\PE\\S\0 1", "\u0410 1")]
    public async Task A5_21_Text_with_an_alphabet_arrives_as_in_the_file(string encoded, string expected)
    {
        (await TextPlaces.ReadAsync(server, encoded)).Should().OnlyContain(t => t.Value == expected);
    }

    // A4.15 accepts the mark at the beginning, and with it the file says itself how its bytes are to be read.
    [Fact, Trait("Rule", "A5.21"), Trait("Rule", "A4.15")]
    public async Task A5_21_Text_of_a_file_with_a_UTF8_mark_arrives_as_in_the_file()
    {
        const string name = "W\u00E4nde \u90E8\u5C4B";
        var file = new IfcFile();
        file.Element(IfcFile.NewGlobalId(), name: name);
        byte[] content = [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(file.ToString())];

        var answer = await (await VersionContent.ReadAsync(server, UploadBody.Of(content))).PageAsync("");

        answer.GetProperty("items").EnumerateArray().Single().GetProperty("name").GetString().Should().Be(name);
    }
}
