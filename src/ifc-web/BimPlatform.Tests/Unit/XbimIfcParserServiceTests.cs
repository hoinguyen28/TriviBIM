using System.Text;
using BimPlatform.Infrastructure.Services;
using FluentAssertions;

namespace BimPlatform.Tests.Unit;

public class XbimIfcParserServiceTests
{
    [Theory]
    [InlineData(@"\S\\ber", "Über")]
    [InlineData(@"\S\'' 5", "§ 5")]
    [InlineData(@"\S\''", "§")]
    [InlineData(@"\X2\00DC\X0\ber", "Über")]
    [InlineData(@"\X2\\X0\a", null)]
    [InlineData(@"\X2\zzzz\X0\", @"\X2\zzzz\X0\")]
    [InlineData(@"C:\Name", @"C:\Name")]
    [InlineData(@"end\", @"end\")]
    [InlineData(@"\X2\D83CDFE0\X0\", null)]
    [InlineData(@"\PZ\", @"\PZ\")]
    public async Task A_text_never_costs_the_elements_behind_it(string encoded, string? expected)
    {
        var data = await ParseAsync($"#1=IFCWALL('0000000000000000000001',$,'{encoded}',$,$,$,$,'t');\n#2=IFCWALL('0000000000000000000002',$,'next',$,$,$,$,$);");

        data.Elements.Should().HaveCount(2);
        data.Elements[1].Name.Should().Be("next");
        if (expected is not null) data.Elements[0].Name.Should().Be(expected);
    }

    [Fact]
    public async Task An_error_of_the_file_is_not_taken_for_a_bad_content()
    {
        var closed = new MemoryStream();
        closed.Dispose();

        await new XbimIfcParserService().Invoking(p => p.ParseAsync(closed)).Should().ThrowAsync<ObjectDisposedException>();
    }

    private static Task<Domain.Interfaces.Services.ParsedIfcData> ParseAsync(string data)
        => new XbimIfcParserService().ParseAsync(new MemoryStream(Encoding.Latin1.GetBytes($"""
            ISO-10303-21;
            HEADER;
            FILE_DESCRIPTION((''),'2;1');
            FILE_NAME('','2026-01-01T00:00:00',(''),(''),'','','');
            FILE_SCHEMA(('IFC2X3'));
            ENDSEC;
            DATA;
            {data}
            ENDSEC;
            END-ISO-10303-21;
            """)));
}
