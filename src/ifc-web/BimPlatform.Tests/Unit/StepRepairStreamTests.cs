using System.Text;
using BimPlatform.Infrastructure.IfcReading;
using FluentAssertions;

namespace BimPlatform.Tests.Unit;

public class StepRepairStreamTests
{
    [Theory]
    [InlineData(@"#1=IFCWALL('a','it''s',$);")]
    [InlineData(@"('\X2\00410042\X0\','\X4\0001F3E0\X0\','\X\E4','\S\d','\PA\','a\\b','\S\\')")]
    [InlineData("#199999999=X(1.5E+10,-7,.T.,9223372036854775807,\"0AF\");")]
    [InlineData(@"('')")]
    [InlineData("a/b/")]
    [InlineData("token_at_the_end")]
    [InlineData(@"\Q\ outside of a text")]
    [InlineData(@"('never closed")]
    [InlineData(@"('ends with a quote'")]
    public void A_good_file_stays_as_it_is(string file) => Repair(file).Should().Be(file);

    [Theory]
    [InlineData(@"'\X2\zzzz\X0\'", @"'\\X2\\zzzz\\X0\\'")]
    [InlineData(@"'\X2\004\X0\'", @"'\\X2\\004\\X0\\'")]
    [InlineData(@"'\X2\0041'", @"'\\X2\\0041'")]
    [InlineData(@"'\X\zz'", @"'\\X\\zz'")]
    [InlineData(@"'C:\Name'", @"'C:\\Name'")]
    [InlineData(@"'\'", @"'\\'")]
    [InlineData(@"'a\' /* it's */ 'b\'", @"'a\\'   'b\\'")]
    [InlineData(@"'\S\'' 5'", @"'\X2\00A7\X0\ 5'")]
    [InlineData(@"'\PE\\S\'''", @"'\PE\\X2\0407\X0\'")]
    public void A_form_that_xbim_cannot_take_is_replaced(string file, string expected) => Repair(file).Should().Be(expected);

    [Fact]
    public void Text_in_utf8_is_encoded_and_other_text_stays()
    {
        const string name = "'b\u00E4\u90E8 \U0001F3E0'";

        Repair(Encoding.UTF8.GetBytes(name)).Should().Be(@"'b\X2\00E4\X0\\X2\90E8\X0\ \X4\0001F3E0\X0\'");
        Repair("'b\u00E4 c'").Should().Be("'b\u00E4 c'");
    }

    [Theory]
    [InlineData("#1 \r\n = X(#2 /* it's **/ ,3);/* / */\n#2=", "#1= X(#2,3); \n#2=")]
    [InlineData("#2147483648=X(#4294967298,#2147483648,#0000000007);", "#2000000000=X(#2000000001,#2000000000,#0000000007);")]
    [InlineData("X(9223372036854775808,-9223372036854775809,12345678901234567890.)", "X(-9223372036854775808,-9223372036854775808,12345678901234567890.)")]
    public void Names_and_numbers_become_ones_that_xbim_can_take(string file, string expected) => Repair(file).Should().Be(expected);

    [Fact]
    public void The_size_of_the_parts_does_not_matter()
    {
        var file = string.Concat(Enumerable.Repeat(@"#1=X('it''s','\X\zz',/* ' */'\X2\0041\X0\');", 9000));

        Repair(file).Should().Be(file.Replace(@"\X\zz", @"\\X\\zz").Replace("/* ' */", " "));
    }

    [Fact]
    public void An_error_of_the_file_is_kept()
    {
        var closed = new MemoryStream();
        closed.Dispose();
        using var stream = new StepRepairStream(closed);

        stream.Invoking(s => s.ReadByte()).Should().Throw<ObjectDisposedException>();
        stream.FileError.Should().BeOfType<ObjectDisposedException>();
    }

    private static string Repair(string file) => Repair(Encoding.Latin1.GetBytes(file));

    private static string Repair(byte[] file)
    {
        using var stream = new StepRepairStream(new MemoryStream(file));
        using var reader = new StreamReader(stream, Encoding.Latin1);
        return reader.ReadToEnd();
    }
}
