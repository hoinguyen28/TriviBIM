using System.Text;
using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>
/// An IFC4 file written line by line. Every method adds one instance at the end and returns its number. Texts are STEP
/// texts without the quotes around them; null writes a missing attribute.
/// </summary>
internal sealed class IfcFile
{
    private readonly List<string> _lines = [];
    private int _last;

    /// <summary>The order of the lines, for tests about relations that stand before the instances they name.</summary>
    public bool IsReversed { get; init; }

    public UploadBody Body => UploadBody.Of(Encoding.ASCII.GetBytes(ToString()));

    public override string ToString() =>
        IfcText.Text(data: string.Join("\n", IsReversed ? Enumerable.Reverse(_lines) : _lines));

    /// <summary>Unique among all files, so that it can also be found in the database.</summary>
    public static string NewGlobalId() => Guid.NewGuid().ToString("N")[..22];

    public int Add(string instance) => AddAs(_last + 1, instance);

    public int AddAs(int number, string instance)
    {
        _lines.Add($"#{number}={instance};");
        _last = Math.Max(_last, number);
        return number;
    }

    public int Element(string globalId, string type = "IFCWALL", string? name = "Wall", string? tag = null, string? description = null, string more = ",$")
        => Add(ElementText(globalId, type, name, tag, description, more));

    public static string ElementText(string globalId, string type = "IFCWALL", string? name = "Wall", string? tag = null, string? description = null, string more = ",$")
        => $"{type}('{globalId}',$,{Text(name)},{Text(description)},$,$,$,{Text(tag)}{more})";

    public int Space(string globalId, string? name = "101", string? longName = null)
        => Add($"IFCSPACE('{globalId}',$,{Text(name)},$,$,$,$,{Text(longName)},.ELEMENT.,.INTERNAL.,$)");

    public int Storey(string? name) => Add($"IFCBUILDINGSTOREY('{NewGlobalId()}',$,{Text(name)},$,$,$,$,$,.ELEMENT.,0.)");

    public int Building(string? name = "Building") => Add($"IFCBUILDING('{NewGlobalId()}',$,{Text(name)},$,$,$,$,$,.ELEMENT.,$,$,$)");

    public int Site(string? name = "Site") => Add($"IFCSITE('{NewGlobalId()}',$,{Text(name)},$,$,$,$,$,.ELEMENT.,$,$,$,$,$)");

    /// <summary>The project of the file with the units that belong to it.</summary>
    public int Project(string? name = "Project", params int[] units)
    {
        var assignment = units.Length == 0 ? "$" : "#" + Add($"IFCUNITASSIGNMENT({List(units)})");
        return Add($"IFCPROJECT('{NewGlobalId()}',$,{Text(name)},$,$,$,$,$,{assignment})");
    }

    public int Aggregate(int whole, params int[] parts) => Add($"IFCRELAGGREGATES('{NewGlobalId()}',$,$,$,#{whole},{List(parts)})");

    public int Contain(int structure, params int[] elements)
        => Add($"IFCRELCONTAINEDINSPATIALSTRUCTURE('{NewGlobalId()}',$,$,$,{List(elements)},#{structure})");

    /// <param name="value">With its type, for example IFCLABEL('x').</param>
    public int Property(string name, string value, int? unit = null)
        => Add($"IFCPROPERTYSINGLEVALUE('{name}',$,{value},{(unit is null ? "$" : "#" + unit)})");

    /// <summary>A property set with these properties, assigned to the object.</summary>
    public int Set(int target, string name, params int[] properties)
    {
        var set = Add($"IFCPROPERTYSET('{NewGlobalId()}',$,'{name}',$,{List(properties)})");
        return Add($"IFCRELDEFINESBYPROPERTIES('{NewGlobalId()}',$,$,$,(#{target}),#{set})");
    }

    public int Unit(string kind, string prefix, string name)
        => Add($"IFCSIUNIT(*,.{kind}.,{(prefix.Length == 0 ? "$" : $".{prefix}.")},.{name}.)");

    /// <summary>A conversion based unit. Its factor does not matter for the tests, only its name.</summary>
    public int ConversionUnit(string kind, string name)
    {
        var dimensions = Add("IFCDIMENSIONALEXPONENTS(1,0,0,0,0,0,0)");
        var si = Unit("LENGTHUNIT", "", "METRE");
        var factor = Add($"IFCMEASUREWITHUNIT(IFCRATIOMEASURE(0.5),#{si})");
        return Add($"IFCCONVERSIONBASEDUNIT(#{dimensions},.{kind}.,'{name}',#{factor})");
    }

    private static string Text(string? text) => text is null ? "$" : $"'{text}'";

    private static string List(int[] numbers) => $"({string.Join(",", numbers.Select(n => "#" + n))})";
}
