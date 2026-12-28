using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rules 21 and 22.</summary>
[Collection(A5Collection.Name)]
public sealed class TextTests(ProjectServer server)
{
    private const int NameLimit = 250;
    private const int ValueLimit = 2000;

    [Theory, Trait("Rule", "A5.21")]
    [InlineData(@"W\X\E4nde", "Wände")]
    [InlineData(@"W\S\dnde", "Wände")]
    [InlineData(@"t\X2\1EA7\X0\ng 2", "tầng 2")]
    [InlineData(@"\X2\90E85C4B\X0\ 1", "部屋 1")]
    [InlineData(@"\X4\0001F3E0\X0\ home", "\U0001F3E0 home")]
    [InlineData(@"\X4\0001F3E000000041\X0\", "\U0001F3E0A")]
    [InlineData(@"it''s", "it's")]
    [InlineData(@"C:\\temp", @"C:\temp")]
    [InlineData(@"one\X\0Atwo", "one\ntwo")]
    [InlineData(@"a, (b); #1=IFCWALL $ *", "a, (b); #1=IFCWALL $ *")]
    public async Task A5_21_Text_arrives_as_in_the_file(string encoded, string expected)
    {
        (await TextPlaces.ReadAsync(server, encoded)).Should().OnlyContain(t => t.Value == expected);
    }

    [Theory, Trait("Rule", "A5.22"), Trait("Rule", "A5.21")]
    [InlineData(@"a\X\00b", "ab")]
    [InlineData(@"\X2\00000041\X0\", "A")]
    [InlineData(@"A\X4\00000000\X0\", "A")]
    public async Task A5_22_Nul_is_left_out(string encoded, string expected)
    {
        (await TextPlaces.ReadAsync(server, encoded)).Should().OnlyContain(t => t.Value == expected);
    }

    [Theory, Trait("Rule", "A5.22")]
    [InlineData(@"\X\00")]
    [InlineData(@"\X\01\X\1F\X\7F")]
    [InlineData(@"\X2\D83C\X0\")]
    [InlineData(@"\X2\DFE0\X0\ x")]
    [InlineData(@"\X4\FFFFFFFF\X0\")]
    [InlineData(@"\X2\FFFFFFFE\X0\")]
    [InlineData(@"\X2\D83CDFE0\X0\")]
    [InlineData("")]
    public async Task A5_22_Strange_text_does_not_stop_the_reading(string encoded)
    {
        await TextPlaces.ReadAsync(server, encoded);
    }

    // What becomes of the broken text itself is not in the contract.
    [Theory, Trait("Rule", "A5.22")]
    [InlineData(@"\X2\zzzz\X0\")]
    [InlineData(@"\X\zz")]
    [InlineData(@"\X2\004100420\X0\")]
    [InlineData(@"\X2\0041")]
    [InlineData(@"\Q\ \")]
    public async Task A5_22_Broken_form_in_a_text_does_not_stop_the_reading_of_the_others(string encoded)
    {
        var file = new IfcFile();
        var (before, after) = (IfcFile.NewGlobalId(), IfcFile.NewGlobalId());
        file.Element(before);
        file.Element(IfcFile.NewGlobalId(), name: encoded, tag: encoded);
        file.Element(after);

        var content = await VersionContent.ReadAsync(server, file);

        (await content.FindIdsAsync("")).Should().Contain([before, after]);
    }

    [Theory, Trait("Rule", "A5.22")]
    [InlineData(NameLimit)]
    [InlineData(ValueLimit)]
    [InlineData(20_000)]
    [InlineData(300_000)]
    public async Task A5_22_Long_text_is_cut_at_its_end(int length)
    {
        // Letters without a pattern: a database can compress others, which hides limits of its indexes.
        var random = new Random(5);
        var text = new string(Enumerable.Range(0, length).Select(_ => (char)random.Next('A', 'Z' + 1)).ToArray());

        foreach (var (place, answer) in await TextPlaces.ReadAsync(server, text))
        {
            text.Should().StartWith(answer, "only the end of the {0} may be cut", place);
            answer!.Length.Should().BeGreaterThanOrEqualTo(Math.Min(length, place == TextPlaces.Value ? ValueLimit : NameLimit), "of the {0}", place);
        }
    }

    [Theory, Trait("Rule", "A5.22")]
    [InlineData("")]
    [InlineData("x")]
    public async Task A5_22_Cut_leaves_no_half_character(string start)
    {
        const string house = "\U0001F3E0";
        var text = start + string.Concat(Enumerable.Repeat(house, 5000));

        foreach (var (place, answer) in await TextPlaces.ReadAsync(server, $@"{start}\X4\{string.Concat(Enumerable.Repeat("0001F3E0", 5000))}\X0\"))
        {
            text.Should().StartWith(answer, "the {0} has only whole characters", place);
            char.IsHighSurrogate(answer![^1]).Should().BeFalse();
            answer.Length.Should().BeGreaterThanOrEqualTo((place == TextPlaces.Value ? ValueLimit : NameLimit) - 1);
        }
    }

    [Fact, Trait("Rule", "A5.22"), Trait("Rule", "A5.13")]
    public async Task A5_22_Tags_and_names_that_differ_only_after_the_cut_do_not_stop_the_reading()
    {
        var start = new string('L', 20_000);
        var file = new IfcFile();
        var wall = file.Element(IfcFile.NewGlobalId(), name: start + "1", tag: start + "1");
        file.Element(IfcFile.NewGlobalId(), name: start + "2", tag: start + "2");
        file.Set(wall, start + "1", file.Property(start + "1", "IFCLABEL('1')"), file.Property(start + "2", "IFCLABEL('2')"));
        file.Set(wall, start + "2", file.Property(start + "1", "IFCLABEL('3')"));
        var tag = new string('T', NameLimit);
        file.Element(IfcFile.NewGlobalId(), tag: tag);

        var content = await VersionContent.ReadAsync(server, file);

        (await content.InfoAsync()).GetProperty("elementCount").GetInt32().Should().Be(3);
        (await content.PageAsync("tag=" + tag)).GetProperty("totalCount").GetInt32().Should().Be(1);
    }
}
