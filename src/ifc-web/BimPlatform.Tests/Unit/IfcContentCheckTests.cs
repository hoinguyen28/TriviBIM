using System.Text;
using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Tests.Acceptance;
using FluentAssertions;

namespace BimPlatform.Tests.Unit;

public sealed class IfcContentCheckTests
{
    private static readonly string Valid = IfcText.Text();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(7)]
    [InlineData(16)]
    [InlineData(17)]
    [InlineData(18)]
    [InlineData(100_000)]
    public void Answer_does_not_depend_on_the_size_of_the_pieces(int size)
    {
        Check("\uFEFF \r\n" + Valid + " \r\n\t ", size).Should().BeTrue();
        Check(Valid[..^1], size).Should().BeFalse("it was cut off");
        Check(Valid + "\nx", size).Should().BeFalse("something follows");
        Check(IfcText.Text("AP203"), size).Should().BeFalse("it is another schema");
    }

    [Theory]
    [InlineData("END-ISO-10303-21 ;")]
    [InlineData("END-ISO- 10303-21;")]
    [InlineData("END-ISO-10303-21;;")]
    public void Changed_end_word_is_refused_also_when_the_pieces_hide_it(string end)
    {
        var text = Valid.TrimEnd().Replace("END-ISO-10303-21;", end);

        foreach (var size in new[] { 1, 3, 100_000 })
            Check(text, size).Should().BeFalse();
    }

    [Theory]
    [InlineData("FILE_SCHEMA(('IFC4'));", true)]
    [InlineData("FILE_SCHEMA /* IFC */ ( ( /* it''s */ 'IFC4' ) ) ;", true)]
    [InlineData("FILE_SCHEMA(('IFC4','AP203'));", true)]
    [InlineData("FILE_SCHEMA(('AP203','IFC4'));", false)]
    [InlineData("FILE_SCHEMA(('IF'));", false)]
    [InlineData("FILE_SCHEMA((''));FILE_NAME('IFC4');", false)]
    [InlineData("FILE_SCHEMA(());FILE_NAME('IFC4');", false)]
    [InlineData("MY_FILE_SCHEMA(('IFC4'));", false)]
    [InlineData("FILE_SCHEMAS(('IFC4'));", false)]
    [InlineData("/* FILE_SCHEMA(('IFC4')); */", false)]
    [InlineData("/**/*FILE_SCHEMA(('IFC4'));", true)]
    [InlineData("/***/FILE_SCHEMA(('IFC4'));", true)]
    [InlineData("FILE_NAME('it''s FILE_SCHEMA((''IFC4''));');", false)]
    [InlineData("ENDSEC;FILE_SCHEMA(('IFC4'));", false)]
    public void Only_the_first_schema_of_the_header_counts(string header, bool expected)
        => Check($"ISO-10303-21;HEADER;{header}ENDSEC;DATA;ENDSEC;END-ISO-10303-21;", 5).Should().Be(expected);

    private static bool Check(string text, int pieceSize)
    {
        var check = new IfcContentCheck();
        foreach (var piece in Encoding.UTF8.GetBytes(text).Chunk(pieceSize))
            check.Add(piece);
        return check.IsCompleteIfc;
    }
}
