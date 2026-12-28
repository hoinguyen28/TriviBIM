using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Interfaces.Services;
using BimPlatform.Domain.ValueObjects;

namespace BimPlatform.Application.ModelVersions.Services;

/// <summary>Turns what the parser found in a file into what is stored.</summary>
public static class IfcContentFactory
{
    private const int GlobalIdLength = 22;

    /// <summary>The elements that count: with a valid GlobalId, and of those that share one the first in the file.</summary>
    public static List<ParsedIfcElement> SelectElements(IEnumerable<ParsedIfcElement> elements)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);
        return elements.Where(e => IsGlobalId(e.GlobalId) && seen.Add(e.GlobalId)).ToList();
    }

    public static IfcModel CreateModel(Guid versionId, ParsedIfcData data, int elementCount)
    {
        var model = new IfcModel(versionId, data.SchemaVersion, Name(data.ProjectName), Name(data.SiteName), Name(data.BuildingName));
        model.SetElementCount(elementCount);
        return model;
    }

    public static (IfcElement Element, IList<PropertySet> PropertySets) CreateElement(Guid modelId, ParsedIfcElement e)
    {
        var element = new IfcElement(modelId, new GlobalId(e.GlobalId), Name(e.Name) ?? "Unnamed",
            StoredText.Clean(e.Description, IfcTextLimits.Description), IfcElementTypes.Of(e.IfcType), e.IfcType,
            Name(e.Tag), Name(e.LongName), Name(e.StoreyName), e.BoundingBox);
        return (element, e.PropertySets.Select(p => CreateProperty(element.Id, p)).ToList());
    }

    private static PropertySet CreateProperty(Guid elementId, ParsedPropertySet p) => new(
        elementId,
        StoredText.Clean(p.SetName, IfcTextLimits.PropertyName)!,
        StoredText.Clean(p.PropertyName, IfcTextLimits.PropertyName)!,
        StoredText.Clean(p.Value, IfcTextLimits.PropertyValue),
        p.Unit,
        p.DataType);

    private static string? Name(string? text) => StoredText.Clean(text, IfcTextLimits.Name);

    // A GlobalId is never repaired: another id would be a wrong one.
    private static bool IsGlobalId(string text)
        => text.Length == GlobalIdLength && StoredText.Clean(text, GlobalIdLength) == text;
}
