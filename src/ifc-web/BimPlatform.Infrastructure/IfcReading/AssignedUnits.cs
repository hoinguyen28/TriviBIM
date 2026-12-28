using Xbim.Ifc4.Interfaces;

namespace BimPlatform.Infrastructure.IfcReading;

/// <summary>The units that the project of a file assigns to the kinds of measures.</summary>
public class AssignedUnits(IIfcProject? project)
{
    private readonly Dictionary<IfcUnitEnum, string?> _names = (project?.UnitsInContext?.Units.OfType<IIfcNamedUnit>() ?? [])
        .GroupBy(unit => unit.UnitType)
        .ToDictionary(units => units.Key, units => IfcUnitNames.Of(units.First() as IIfcUnit));

    /// <param name="measureType">The name of the IFC type in upper case.</param>
    public string? UnitOf(string measureType)
        => TypeOf(measureType) is { } type ? _names.GetValueOrDefault(type) : null;

    private static IfcUnitEnum? TypeOf(string measureType) => measureType switch
    {
        "IFCLENGTHMEASURE" or "IFCPOSITIVELENGTHMEASURE" or "IFCNONNEGATIVELENGTHMEASURE" => IfcUnitEnum.LENGTHUNIT,
        "IFCAREAMEASURE" => IfcUnitEnum.AREAUNIT,
        "IFCVOLUMEMEASURE" => IfcUnitEnum.VOLUMEUNIT,
        "IFCPLANEANGLEMEASURE" or "IFCPOSITIVEPLANEANGLEMEASURE" => IfcUnitEnum.PLANEANGLEUNIT,
        "IFCMASSMEASURE" => IfcUnitEnum.MASSUNIT,
        "IFCTIMEMEASURE" => IfcUnitEnum.TIMEUNIT,
        _ => null
    };
}
