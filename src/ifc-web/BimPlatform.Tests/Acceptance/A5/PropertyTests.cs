using System.Globalization;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rules 16, 17 and 20.</summary>
[Collection(A5Collection.Name)]
public sealed class PropertyTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A5.16")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A5_16_Only_single_values_of_the_sets_of_the_element_itself(bool isRoom)
    {
        var file = new IfcFile();
        var globalId = IfcFile.NewGlobalId();
        var target = isRoom ? file.Space(globalId) : file.Element(globalId);
        var other = file.Element(IfcFile.NewGlobalId());
        var typeSet = file.Add($"IFCPROPERTYSET('{IfcFile.NewGlobalId()}',$,'Set of the type',$,(#{file.Property("Type", "IFCLABEL('type')")}))");
        var type = file.Add(isRoom
            ? $"IFCSPACETYPE('{IfcFile.NewGlobalId()}',$,'Type',$,$,(#{typeSet}),$,$,$,.INTERNAL.,$)"
            : $"IFCWALLTYPE('{IfcFile.NewGlobalId()}',$,'Type',$,$,(#{typeSet}),$,$,$,.STANDARD.)");
        file.Add($"IFCRELDEFINESBYTYPE('{IfcFile.NewGlobalId()}',$,$,$,(#{target}),#{type})");
        file.Set(other, "Set of the other", file.Property("Other", "IFCLABEL('other')"));
        var enumeration = file.Add("IFCPROPERTYENUMERATEDVALUE('Enumeration',$,(IFCLABEL('one')),$)");
        file.Set(target, "First", file.Property("A", "IFCLABEL('1')"), enumeration, file.Property("B", "IFCLABEL('2')"));
        file.Set(target, "Second", file.Property("A", "IFCLABEL('3')"));
        var quantity = file.Add("IFCQUANTITYCOUNT('Count',$,$,3.,$)");
        var quantities = file.Add($"IFCELEMENTQUANTITY('{IfcFile.NewGlobalId()}',$,'Quantities',$,$,(#{quantity}))");
        file.Add($"IFCRELDEFINESBYPROPERTIES('{IfcFile.NewGlobalId()}',$,$,$,(#{target}),#{quantities})");

        var content = await VersionContent.ReadAsync(server, file);

        (await content.PropertiesAsync(globalId)).Should().BeEquivalentTo(new[]
        {
            new ReadProperty("First", "A", "1", null, "string"),
            new ReadProperty("First", "B", "2", null, "string"),
            new ReadProperty("Second", "A", "3", null, "string"),
        });
    }

    [Theory, Trait("Rule", "A5.20"), Trait("Rule", "A5.17"), Trait("Rule", "A5.18")]
    [InlineData("IFCLABEL('text')", "text", "string")]
    [InlineData("IFCTEXT('1,5')", "1,5", "string")]
    [InlineData("IFCIDENTIFIER('0012')", "0012", "string")]
    [InlineData("IFCBOOLEAN(.T.)", "true", "bool")]
    [InlineData("IFCBOOLEAN(.F.)", "false", "bool")]
    [InlineData("IFCINTEGER(2000000000)", "2000000000", "integer")]
    [InlineData("IFCINTEGER(-7)", "-7", "integer")]
    [InlineData("IFCREAL(0.25)", "0.25", "double")]
    [InlineData("IFCRATIOMEASURE(0.5)", "0.5", "double")]
    [InlineData("IFCPOSITIVERATIOMEASURE(1.25)", "1.25", "double")]
    [InlineData("IFCNORMALISEDRATIOMEASURE(0.75)", "0.75", "double")]
    [InlineData("IFCCOUNTMEASURE(3)", "3", "double")]
    public async Task A5_20_Value_without_a_unit_has_its_data_type(string value, string expected, string dataType)
    {
        var property = await ReadPropertyAsync(value);

        property.DataType.Should().Be(dataType);
        property.Unit.Should().BeNull("the project gives units only for measures of another kind");
        if (dataType == "double") ParseNumber(property.Value).Should().Be(ParseNumber(expected));
        else property.Value.Should().Be(expected);
    }

    [Theory, Trait("Rule", "A5.20")]
    [InlineData("IFCLENGTHMEASURE")]
    [InlineData("IFCPOSITIVELENGTHMEASURE")]
    [InlineData("IFCNONNEGATIVELENGTHMEASURE")]
    [InlineData("IFCAREAMEASURE")]
    [InlineData("IFCVOLUMEMEASURE")]
    [InlineData("IFCPLANEANGLEMEASURE")]
    [InlineData("IFCPOSITIVEPLANEANGLEMEASURE")]
    [InlineData("IFCMASSMEASURE")]
    [InlineData("IFCTIMEMEASURE")]
    [InlineData("IFCPOWERMEASURE")]
    [InlineData("IFCTHERMALTRANSMITTANCEMEASURE")]
    [InlineData("IFCTHERMODYNAMICTEMPERATUREMEASURE")]
    [InlineData("IFCMASSDENSITYMEASURE")]
    [InlineData("IFCVOLUMETRICFLOWRATEMEASURE")]
    public async Task A5_20_Measure_is_a_double(string type)
    {
        var property = await ReadPropertyAsync($"{type}(12.5)");

        property.DataType.Should().Be("double");
        ParseNumber(property.Value).Should().Be(12.5);
    }

    [Theory, Trait("Rule", "A5.17")]
    [InlineData("4000.0000000000005")]
    [InlineData("0.1")]
    [InlineData("-0.017453292519943278")]
    [InlineData("1.5E-7")]
    [InlineData("1.E10")]
    [InlineData("123456789012.125")]
    [InlineData("1234567.")]
    [InlineData("0.")]
    public async Task A5_17_Number_is_the_same_as_in_the_file(string number)
    {
        foreach (var type in new[] { "IFCLENGTHMEASURE", "IFCREAL", "IFCAREAMEASURE" })
            ParseNumber((await ReadPropertyAsync($"{type}({number})")).Value).Should().Be(ParseNumber(number));
    }

    private static double ParseNumber(string? text) =>
        double.Parse(text!, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent, CultureInfo.InvariantCulture);

    private async Task<ReadProperty> ReadPropertyAsync(string value)
    {
        var globalId = IfcFile.NewGlobalId();
        var file = new IfcFile();
        file.Project("Project", file.Unit("LENGTHUNIT", "MILLI", "METRE"), file.Unit("AREAUNIT", "", "SQUARE_METRE"));
        file.Set(file.Element(globalId), "Set", file.Property("Name", value));
        return (await (await VersionContent.ReadAsync(server, file)).PropertiesAsync(globalId)).Single();
    }
}
