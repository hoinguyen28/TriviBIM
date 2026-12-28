using BimPlatform.Infrastructure.IfcReading;
using FluentAssertions;
using Xbim.Ifc4.Interfaces;

namespace BimPlatform.Tests.Unit;

public class IfcUnitNamesTests
{
    [Theory]
    [InlineData(IfcUnitEnum.LENGTHUNIT, IfcSIUnitName.METRE, null, "m")]
    [InlineData(IfcUnitEnum.LENGTHUNIT, IfcSIUnitName.METRE, IfcSIPrefix.MILLI, "mm")]
    [InlineData(IfcUnitEnum.LENGTHUNIT, IfcSIUnitName.METRE, IfcSIPrefix.MICRO, null)]
    [InlineData(IfcUnitEnum.AREAUNIT, IfcSIUnitName.SQUARE_METRE, IfcSIPrefix.CENTI, "cm²")]
    [InlineData(IfcUnitEnum.VOLUMEUNIT, IfcSIUnitName.CUBIC_METRE, IfcSIPrefix.DECI, "dm³")]
    [InlineData(IfcUnitEnum.MASSUNIT, IfcSIUnitName.GRAM, IfcSIPrefix.MEGA, "t")]
    [InlineData(IfcUnitEnum.MASSUNIT, IfcSIUnitName.GRAM, IfcSIPrefix.MILLI, null)]
    [InlineData(IfcUnitEnum.TIMEUNIT, IfcSIUnitName.SECOND, IfcSIPrefix.MILLI, null)]
    [InlineData(IfcUnitEnum.PLANEANGLEUNIT, IfcSIUnitName.RADIAN, null, "rad")]
    [InlineData(IfcUnitEnum.FORCEUNIT, IfcSIUnitName.NEWTON, null, null)]
    public void Si_units(IfcUnitEnum type, IfcSIUnitName name, IfcSIPrefix? prefix, string? expected)
        => IfcUnitNames.OfSi(type, name, prefix).Should().Be(expected);

    [Theory]
    [InlineData(IfcUnitEnum.LENGTHUNIT, "foot", "ft")]
    [InlineData(IfcUnitEnum.AREAUNIT, "Square Foot", "ft²")]
    [InlineData(IfcUnitEnum.PLANEANGLEUNIT, "DEGREE", "°")]
    [InlineData(IfcUnitEnum.THERMODYNAMICTEMPERATUREUNIT, "DEGREE", null)]
    [InlineData(IfcUnitEnum.LENGTHUNIT, "US SURVEY FOOT", null)]
    [InlineData(IfcUnitEnum.LENGTHUNIT, null, null)]
    public void Conversion_based_units(IfcUnitEnum type, string? name, string? expected)
        => IfcUnitNames.OfConversionBased(type, name).Should().Be(expected);
}
