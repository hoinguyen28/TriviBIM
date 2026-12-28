using Xbim.Ifc4.Interfaces;

namespace BimPlatform.Infrastructure.IfcReading;

/// <summary>How units are written. Null for every unit that has no name here.</summary>
public static class IfcUnitNames
{
    private static readonly Dictionary<(IfcUnitEnum, string), string> ConversionBased = new()
    {
        [(IfcUnitEnum.LENGTHUNIT, "INCH")] = "in",
        [(IfcUnitEnum.LENGTHUNIT, "FOOT")] = "ft",
        [(IfcUnitEnum.AREAUNIT, "SQUARE INCH")] = "in²",
        [(IfcUnitEnum.AREAUNIT, "SQUARE FOOT")] = "ft²",
        [(IfcUnitEnum.VOLUMEUNIT, "CUBIC INCH")] = "in³",
        [(IfcUnitEnum.VOLUMEUNIT, "CUBIC FOOT")] = "ft³",
        [(IfcUnitEnum.PLANEANGLEUNIT, "DEGREE")] = "°"
    };

    public static string? Of(IIfcUnit? unit) => unit switch
    {
        IIfcSIUnit si => OfSi(si.UnitType, si.Name, si.Prefix),
        IIfcConversionBasedUnit other => OfConversionBased(other.UnitType, other.Name.ToString()),
        _ => null
    };

    public static string? OfConversionBased(IfcUnitEnum type, string? name)
        => ConversionBased.GetValueOrDefault((type, name?.Trim().ToUpperInvariant() ?? ""));

    public static string? OfSi(IfcUnitEnum type, IfcSIUnitName name, IfcSIPrefix? prefix) => (type, name) switch
    {
        (IfcUnitEnum.LENGTHUNIT, IfcSIUnitName.METRE) => Metre(prefix),
        (IfcUnitEnum.AREAUNIT, IfcSIUnitName.SQUARE_METRE) => Metre(prefix) is { } metre ? metre + "²" : null,
        (IfcUnitEnum.VOLUMEUNIT, IfcSIUnitName.CUBIC_METRE) => Metre(prefix) is { } metre ? metre + "³" : null,
        (IfcUnitEnum.MASSUNIT, IfcSIUnitName.GRAM) => prefix switch
        {
            null => "g",
            IfcSIPrefix.KILO => "kg",
            IfcSIPrefix.MEGA => "t",
            _ => null
        },
        (IfcUnitEnum.PLANEANGLEUNIT, IfcSIUnitName.RADIAN) when prefix is null => "rad",
        (IfcUnitEnum.TIMEUNIT, IfcSIUnitName.SECOND) when prefix is null => "s",
        _ => null
    };

    private static string? Metre(IfcSIPrefix? prefix) => prefix switch
    {
        null => "m",
        IfcSIPrefix.MILLI => "mm",
        IfcSIPrefix.CENTI => "cm",
        IfcSIPrefix.DECI => "dm",
        IfcSIPrefix.KILO => "km",
        _ => null
    };
}
