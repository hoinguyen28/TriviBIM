using System.Globalization;
using System.Text.RegularExpressions;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Support;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rule 23, and the other rules about elements on the same real files. The expected values come from the text of the files.</summary>
[Collection(A5Collection.Name)]
public sealed partial class HouseTests(ProjectServer server)
{
    public static TheoryData<string> Houses => new("house-v1.ifc", "house-v2.ifc", "house-v2-ifc4.ifc");

    [Theory, Trait("Rule", "A5.23"), Trait("Rule", "A5.10"), Trait("Rule", "A5.12"), Trait("Rule", "A5.14")]
    [MemberData(nameof(Houses))]
    public async Task A5_23_Elements_are_exactly_those_of_the_file(string name)
    {
        var file = StepFile.Read(PathOf(name));
        var content = await ReadAsync(name);

        var items = await content.ListAsync();

        var expected = file.Elements.Select(e => (
            GlobalId: StepFile.TextOf(e.Arguments[0]), e.Type,
            Tag: e.Type == "IFCSPACE" ? null : StepFile.TextOf(e.Arguments[7]),
            LongName: e.Type == "IFCSPACE" ? StepFile.TextOf(e.Arguments[7]) : null,
            Name: StepFile.TextOf(e.Arguments[2]), Storey: file.StoreyOf(e))).ToList();
        expected.Should().HaveCount(50, "setup: 48 elements and 2 rooms were counted by hand");
        items.Select(i => (
            GlobalId: i.GetProperty("globalId").GetString(), Type: i.GetProperty("ifcType").GetString()!,
            Tag: i.Text("tag"), LongName: i.Text("longName"),
            Name: i.GetProperty("name").GetString(), Storey: i.GetProperty("storeyName").GetString())).Should().BeEquivalentTo(expected);
        (await content.InfoAsync()).GetProperty("elementCount").GetInt32().Should().Be(expected.Count);
    }

    [Theory, Trait("Rule", "A5.16"), Trait("Rule", "A5.17"), Trait("Rule", "A5.18"), Trait("Rule", "A5.20")]
    [MemberData(nameof(Houses))]
    public async Task A5_16_Properties_are_those_of_the_file_with_their_units(string name)
    {
        var file = StepFile.Read(PathOf(name));
        var content = await ReadAsync(name);
        var compared = 0;

        foreach (var element in file.Elements)
        {
            var globalId = StepFile.TextOf(element.Arguments[0])!;
            var expected = file.PropertiesOf(element).Select(p => Expected(p.Set, p.Property)).ToList();

            var answered = await content.PropertiesAsync(globalId);

            answered.Select(WithoutOtherUnit).Should().BeEquivalentTo(expected, "these are the properties of {0}", globalId);
            compared += expected.Count;
        }
        compared.Should().BeGreaterThan(300, "setup: the sample has many properties");
    }

    private static ReadProperty Expected(string set, StepInstance property)
    {
        var value = Value().Match(property.Arguments[2]);
        var (type, text) = (value.Groups[1].Value, value.Groups[2].Value);
        var (dataType, unit) = type switch
        {
            "IFCLABEL" or "IFCTEXT" or "IFCIDENTIFIER" => ("string", (string?)null),
            "IFCBOOLEAN" => ("bool", null),
            "IFCINTEGER" => ("integer", null),
            "IFCLENGTHMEASURE" or "IFCPOSITIVELENGTHMEASURE" => ("double", "mm"),
            "IFCAREAMEASURE" => ("double", "m²"),
            "IFCVOLUMEMEASURE" => ("double", "m³"),
            "IFCPLANEANGLEMEASURE" => ("double", "°"),
            _ => ("double", null),
        };
        return new ReadProperty(set, StepFile.TextOf(property.Arguments[0])!, dataType switch
        {
            "string" => StepFile.TextOf(text),
            "bool" => text == ".T." ? "true" : "false",
            "double" => Number(text),
            _ => text,
        }, unit, dataType);
    }

    // The contract allows a name for other units, such as W, but does not fix it. A number may have another form than in the file.
    private static ReadProperty WithoutOtherUnit(ReadProperty property) => property with
    {
        Value = property.DataType == "double" ? Number(property.Value!) : property.Value,
        Unit = property.Unit is not null && UnitNames.Agreed.Contains(property.Unit) ? property.Unit : null,
    };

    private static string Number(string text) =>
        double.Parse(text, NumberStyles.Float, CultureInfo.InvariantCulture).ToString("R", CultureInfo.InvariantCulture);

    private Task<VersionContent> ReadAsync(string name) =>
        VersionContent.ReadAsync(server, new UploadBody("file", name, File.ReadAllBytes(PathOf(name))));

    private static string PathOf(string name) => Path.Combine(Path.GetDirectoryName(Fixtures.HouseV1)!, name);

    [GeneratedRegex(@"^([A-Z0-9]+)\((.*)\)$")]
    private static partial Regex Value();
}
