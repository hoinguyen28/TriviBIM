using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rules 18 and 19.</summary>
[Collection(A5Collection.Name)]
public sealed class UnitTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A5.19"), Trait("Rule", "A5.18")]
    [InlineData("LENGTHUNIT", "MILLI", "METRE", "IFCLENGTHMEASURE", "mm")]
    [InlineData("LENGTHUNIT", "CENTI", "METRE", "IFCLENGTHMEASURE", "cm")]
    [InlineData("LENGTHUNIT", "DECI", "METRE", "IFCLENGTHMEASURE", "dm")]
    [InlineData("LENGTHUNIT", "", "METRE", "IFCLENGTHMEASURE", "m")]
    [InlineData("LENGTHUNIT", "KILO", "METRE", "IFCLENGTHMEASURE", "km")]
    [InlineData("LENGTHUNIT", "MILLI", "METRE", "IFCPOSITIVELENGTHMEASURE", "mm")]
    [InlineData("LENGTHUNIT", "MILLI", "METRE", "IFCNONNEGATIVELENGTHMEASURE", "mm")]
    [InlineData("AREAUNIT", "MILLI", "SQUARE_METRE", "IFCAREAMEASURE", "mm²")]
    [InlineData("AREAUNIT", "CENTI", "SQUARE_METRE", "IFCAREAMEASURE", "cm²")]
    [InlineData("AREAUNIT", "DECI", "SQUARE_METRE", "IFCAREAMEASURE", "dm²")]
    [InlineData("AREAUNIT", "", "SQUARE_METRE", "IFCAREAMEASURE", "m²")]
    [InlineData("AREAUNIT", "KILO", "SQUARE_METRE", "IFCAREAMEASURE", "km²")]
    [InlineData("VOLUMEUNIT", "MILLI", "CUBIC_METRE", "IFCVOLUMEMEASURE", "mm³")]
    [InlineData("VOLUMEUNIT", "CENTI", "CUBIC_METRE", "IFCVOLUMEMEASURE", "cm³")]
    [InlineData("VOLUMEUNIT", "DECI", "CUBIC_METRE", "IFCVOLUMEMEASURE", "dm³")]
    [InlineData("VOLUMEUNIT", "", "CUBIC_METRE", "IFCVOLUMEMEASURE", "m³")]
    [InlineData("VOLUMEUNIT", "KILO", "CUBIC_METRE", "IFCVOLUMEMEASURE", "km³")]
    [InlineData("PLANEANGLEUNIT", "", "RADIAN", "IFCPLANEANGLEMEASURE", "rad")]
    [InlineData("PLANEANGLEUNIT", "", "RADIAN", "IFCPOSITIVEPLANEANGLEMEASURE", "rad")]
    [InlineData("MASSUNIT", "", "GRAM", "IFCMASSMEASURE", "g")]
    [InlineData("MASSUNIT", "KILO", "GRAM", "IFCMASSMEASURE", "kg")]
    [InlineData("MASSUNIT", "MEGA", "GRAM", "IFCMASSMEASURE", "t")]
    [InlineData("TIMEUNIT", "", "SECOND", "IFCTIMEMEASURE", "s")]
    public async Task A5_19_Metric_unit_of_the_project(string kind, string prefix, string name, string measure, string expected)
    {
        var file = new IfcFile();

        (await ReadUnitAsync(file, measure, projectUnits: [file.Unit(kind, prefix, name)])).Should().Be(expected);
    }

    [Theory, Trait("Rule", "A5.19"), Trait("Rule", "A5.18")]
    [InlineData("LENGTHUNIT", "INCH", "IFCLENGTHMEASURE", "in")]
    [InlineData("LENGTHUNIT", "inch", "IFCLENGTHMEASURE", "in")]
    [InlineData("LENGTHUNIT", "FOOT", "IFCPOSITIVELENGTHMEASURE", "ft")]
    [InlineData("AREAUNIT", "SQUARE INCH", "IFCAREAMEASURE", "in²")]
    [InlineData("AREAUNIT", "Square Foot", "IFCAREAMEASURE", "ft²")]
    [InlineData("VOLUMEUNIT", "CUBIC INCH", "IFCVOLUMEMEASURE", "in³")]
    [InlineData("VOLUMEUNIT", "cubic foot", "IFCVOLUMEMEASURE", "ft³")]
    [InlineData("PLANEANGLEUNIT", "DEGREE", "IFCPLANEANGLEMEASURE", "°")]
    [InlineData("PLANEANGLEUNIT", "Degree", "IFCPLANEANGLEMEASURE", "°")]
    public async Task A5_19_Conversion_based_unit_of_the_project(string kind, string name, string measure, string expected)
    {
        var file = new IfcFile();

        (await ReadUnitAsync(file, measure, projectUnits: [file.ConversionUnit(kind, name)])).Should().Be(expected);
    }

    [Theory, Trait("Rule", "A5.18")]
    [InlineData("IFCINTEGER(5)")]
    [InlineData("IFCREAL(5.)")]
    [InlineData("IFCCOUNTMEASURE(5)")]
    [InlineData("IFCRATIOMEASURE(5.)")]
    [InlineData("IFCPOSITIVERATIOMEASURE(5.)")]
    [InlineData("IFCNORMALISEDRATIOMEASURE(0.5)")]
    [InlineData("IFCLABEL('5')")]
    [InlineData("IFCTEXT('length')")]
    [InlineData("IFCIDENTIFIER('5')")]
    [InlineData("IFCBOOLEAN(.T.)")]
    public async Task A5_18_Kind_without_a_unit_has_none(string value)
    {
        var file = new IfcFile();

        (await ReadUnitOfAsync(file, value, null, AllProjectUnits(file))).Should().BeNull();
    }

    [Theory, Trait("Rule", "A5.18"), Trait("Rule", "A5.19")]
    [InlineData("IFCLENGTHMEASURE(5.)")]
    [InlineData("IFCREAL(5.)")]
    [InlineData("IFCRATIOMEASURE(5.)")]
    public async Task A5_18_Unit_at_the_property_comes_first(string value)
    {
        var file = new IfcFile();
        var projectUnits = AllProjectUnits(file);

        (await ReadUnitOfAsync(file, value, file.Unit("LENGTHUNIT", "CENTI", "METRE"), projectUnits)).Should().Be("cm");
    }

    [Theory, Trait("Rule", "A5.18")]
    [InlineData("IFCLENGTHMEASURE")]
    [InlineData("IFCAREAMEASURE")]
    [InlineData("IFCVOLUMEMEASURE")]
    [InlineData("IFCMASSMEASURE")]
    [InlineData("IFCPLANEANGLEMEASURE")]
    [InlineData("IFCTIMEMEASURE")]
    public async Task A5_18_Unit_that_the_project_does_not_give_is_null(string measure)
    {
        var withoutAny = new IfcFile();
        (await ReadUnitAsync(withoutAny, measure, projectUnits: [])).Should().BeNull("the project has no units");

        // The other units stand in the file, but the project does not assign them.
        var withoutThis = new IfcFile();
        AllProjectUnits(withoutThis);
        withoutThis.Add($"IFCUNITASSIGNMENT((#{withoutThis.Unit("LENGTHUNIT", "", "METRE")},#{withoutThis.Unit("AREAUNIT", "", "SQUARE_METRE")}))");
        var frequency = withoutThis.Unit("FREQUENCYUNIT", "", "HERTZ");
        (await ReadUnitAsync(withoutThis, measure, projectUnits: [frequency])).Should().BeNull("the project assigns only another unit");
    }

    [Fact, Trait("Rule", "A5.18")]
    public async Task A5_18_Units_outside_of_the_project_do_not_count()
    {
        var file = new IfcFile();
        file.Add($"IFCUNITASSIGNMENT((#{file.Unit("LENGTHUNIT", "", "METRE")}))");

        (await ReadUnitAsync(file, "IFCLENGTHMEASURE", projectUnits: [file.Unit("LENGTHUNIT", "MILLI", "METRE")])).Should().Be("mm");
    }

    [Theory, Trait("Rule", "A5.19"), Trait("Rule", "A5.18")]
    [InlineData("YARD at the property")]
    [InlineData("YARD in the project")]
    [InlineData("MICRO METRE at the property")]
    [InlineData("HECTO METRE in the project")]
    [InlineData("MEGA SQUARE_METRE in the project")]
    [InlineData("MILLI GRAM in the project")]
    [InlineData("MILLI SECOND in the project")]
    [InlineData("MINUTE at the property")]
    [InlineData("context dependent at the property")]
    [InlineData("derived at the property")]
    [InlineData("power in the project")]
    [InlineData("temperature in the project")]
    [InlineData("density in the project")]
    public async Task A5_19_Other_unit_is_never_named_as_a_wrong_one(string unit)
    {
        var file = new IfcFile();
        var projectUnits = AllProjectUnits(file);

        var answer = unit switch
        {
            "YARD at the property" => await ReadUnitOfAsync(file, "IFCLENGTHMEASURE(5.)", file.ConversionUnit("LENGTHUNIT", "YARD"), projectUnits),
            "YARD in the project" => await ReadUnitAsync(file, "IFCLENGTHMEASURE", [file.ConversionUnit("LENGTHUNIT", "YARD")]),
            "MICRO METRE at the property" => await ReadUnitOfAsync(file, "IFCLENGTHMEASURE(5.)", file.Unit("LENGTHUNIT", "MICRO", "METRE"), projectUnits),
            "HECTO METRE in the project" => await ReadUnitAsync(file, "IFCLENGTHMEASURE", [file.Unit("LENGTHUNIT", "HECTO", "METRE")]),
            "MEGA SQUARE_METRE in the project" => await ReadUnitAsync(file, "IFCAREAMEASURE", [file.Unit("AREAUNIT", "MEGA", "SQUARE_METRE")]),
            "MILLI GRAM in the project" => await ReadUnitAsync(file, "IFCMASSMEASURE", [file.Unit("MASSUNIT", "MILLI", "GRAM")]),
            "MILLI SECOND in the project" => await ReadUnitAsync(file, "IFCTIMEMEASURE", [file.Unit("TIMEUNIT", "MILLI", "SECOND")]),
            "MINUTE at the property" => await ReadUnitOfAsync(file, "IFCTIMEMEASURE(5.)", file.ConversionUnit("TIMEUNIT", "MINUTE"), projectUnits),
            "context dependent at the property" => await ReadUnitOfAsync(file, "IFCLENGTHMEASURE(5.)",
                file.Add($"IFCCONTEXTDEPENDENTUNIT(#{file.Add("IFCDIMENSIONALEXPONENTS(1,0,0,0,0,0,0)")},.LENGTHUNIT.,'STEP')"), projectUnits),
            "derived at the property" => await ReadUnitOfAsync(file, "IFCLENGTHMEASURE(5.)", MetresPerSecond(file), projectUnits),
            "power in the project" => await ReadUnitAsync(file, "IFCPOWERMEASURE", projectUnits),
            "temperature in the project" => await ReadUnitAsync(file, "IFCTHERMODYNAMICTEMPERATUREMEASURE", projectUnits),
            "density in the project" => await ReadUnitAsync(file, "IFCMASSDENSITYMEASURE", projectUnits),
            _ => throw new ArgumentOutOfRangeException(nameof(unit)),
        };

        UnitNames.Agreed.Should().NotContain(answer ?? "", "this is another unit: {0}", unit);
    }

    private static int MetresPerSecond(IfcFile file)
    {
        var metre = file.Add($"IFCDERIVEDUNITELEMENT(#{file.Unit("LENGTHUNIT", "", "METRE")},1)");
        var second = file.Add($"IFCDERIVEDUNITELEMENT(#{file.Unit("TIMEUNIT", "", "SECOND")},-1)");
        return file.Add($"IFCDERIVEDUNIT((#{metre},#{second}),.LINEARVELOCITYUNIT.,$)");
    }

    private static int[] AllProjectUnits(IfcFile file) =>
    [
        file.Unit("LENGTHUNIT", "MILLI", "METRE"), file.Unit("AREAUNIT", "", "SQUARE_METRE"), file.Unit("VOLUMEUNIT", "", "CUBIC_METRE"),
        file.Unit("PLANEANGLEUNIT", "", "RADIAN"), file.Unit("MASSUNIT", "KILO", "GRAM"), file.Unit("TIMEUNIT", "", "SECOND"),
        file.Unit("POWERUNIT", "", "WATT"), file.Unit("THERMODYNAMICTEMPERATUREUNIT", "", "KELVIN"),
    ];

    private Task<string?> ReadUnitAsync(IfcFile file, string measure, int[] projectUnits) =>
        ReadUnitOfAsync(file, measure + "(5.)", null, projectUnits);

    private async Task<string?> ReadUnitOfAsync(IfcFile file, string value, int? unit, int[] projectUnits)
    {
        file.Project("Project", projectUnits);
        var globalId = IfcFile.NewGlobalId();
        file.Set(file.Element(globalId), "Set", file.Property("Name", value, unit));
        return (await (await VersionContent.ReadAsync(server, file)).PropertiesAsync(globalId)).Should().ContainSingle().Subject.Unit;
    }
}
