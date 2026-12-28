using System.Collections;
using System.Globalization;
using BimPlatform.Domain.Interfaces.Services;
using Xbim.Common;
using Xbim.Ifc4.Interfaces;

namespace BimPlatform.Infrastructure.IfcReading;

/// <summary>The single values of the property sets that are assigned to the elements themselves.</summary>
public class ElementProperties
{
    private readonly AssignedUnits _units;
    private readonly Dictionary<int, List<IReadOnlyList<ParsedPropertySet>>> _setsOfElements = [];

    // One pass over the relations: xBIM would search all of them for each element. A set is often shared.
    public ElementProperties(IModel model, AssignedUnits units)
    {
        _units = units;
        var sets = new Dictionary<int, IReadOnlyList<ParsedPropertySet>>();
        foreach (var relation in model.Instances.OfType<IIfcRelDefinesByProperties>())
        {
            if (relation.RelatingPropertyDefinition is not IIfcPropertySet set) continue;
            if (!sets.TryGetValue(set.EntityLabel, out var values)) sets[set.EntityLabel] = values = Read(set);

            foreach (var label in relation.RelatedObjects.Select(o => o.EntityLabel).Distinct())
            {
                if (!_setsOfElements.TryGetValue(label, out var ofElement)) _setsOfElements[label] = ofElement = [];
                ofElement.Add(values);
            }
        }
    }

    public IReadOnlyList<ParsedPropertySet> Of(IPersistEntity element)
        => _setsOfElements.TryGetValue(element.EntityLabel, out var sets) ? sets.SelectMany(values => values).ToList() : [];

    private List<ParsedPropertySet> Read(IIfcPropertySet set)
    {
        var setName = set.Name?.ToString() ?? "Unknown";
        return set.HasProperties.OfType<IIfcPropertySingleValue>().Select(property =>
        {
            var type = property.NominalValue?.GetType().Name.ToUpperInvariant();
            var dataType = DataTypeOf(type);
            var unit = property.NominalValue is null ? null
                : property.Unit is { } own ? IfcUnitNames.Of(own)
                : _units.UnitOf(type!);
            return new ParsedPropertySet(setName, property.Name.ToString(), Format(property.NominalValue), unit, dataType);
        }).ToList();
    }

    private static string DataTypeOf(string? type) => type switch
    {
        null => "null",
        _ when type.Contains("BOOLEAN") => "bool",
        _ when type.Contains("INTEGER") => "integer",
        _ when type.Contains("REAL") || type.Contains("MEASURE") || type.Contains("RATIO")
            || type.Contains("ANGLE") || type.Contains("PARAMETER") => "double",
        _ => "string"
    };

    private static string? FormatNumber(object number) => Convert.ToString(number, CultureInfo.InvariantCulture);

    private static string? Format(IIfcValue? value) => value?.Value switch
    {
        bool yes when value is not Xbim.Ifc4.MeasureResource.IfcLogical => yes ? "true" : "false",
        StepToken.TooLargeInteger => null,
        IFormattable number => FormatNumber(number),
        IEnumerable numbers and not string => $"({string.Join(",", numbers.Cast<object>().Select(FormatNumber))})",
        _ => value?.ToString()
    };
}
