using System.Globalization;
using System.Text.RegularExpressions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>
/// A simple reading of the sample files as text, independent of the library of the server. It needs one instance in a
/// line and texts in ASCII, which is so in the samples.
/// </summary>
internal sealed partial class StepFile
{
    // Every type of the sample files that is a subtype of IfcElement, picked by hand from the schema.
    private static readonly HashSet<string> ElementTypes =
    [
        "IFCWALL", "IFCWALLSTANDARDCASE", "IFCDOOR", "IFCWINDOW", "IFCFURNISHINGELEMENT", "IFCFURNITURE", "IFCCURTAINWALL",
        "IFCMEMBER", "IFCPLATE", "IFCCOLUMN", "IFCBEAM", "IFCSLAB", "IFCOPENINGELEMENT",
    ];

    private readonly Dictionary<int, StepInstance> _instances;

    private StepFile(IEnumerable<StepInstance> instances) => _instances = instances.ToDictionary(i => i.Number);

    public static StepFile Read(string path) => new(File.ReadLines(path).Select(l => Line().Match(l)).Where(m => m.Success)
        .Select(m => new StepInstance(NumberOf(m.Groups[1].Value), m.Groups[2].Value, Split(m.Groups[3].Value))));

    public IEnumerable<StepInstance> Elements => _instances.Values.Where(i => ElementTypes.Contains(i.Type) || i.Type == "IFCSPACE");

    public StepInstance this[string reference] => _instances[NumberOf(reference)];

    /// <summary>The single values of the sets that are assigned to the element, with the name of the set.</summary>
    public IEnumerable<(string Set, StepInstance Property)> PropertiesOf(StepInstance element) =>
        from relation in OfType("IFCRELDEFINESBYPROPERTIES")
        where Split(relation.Arguments[4]).Contains("#" + element.Number)
        let set = this[relation.Arguments[5]]
        where set.Type == "IFCPROPERTYSET"
        from property in Split(set.Arguments[4]).Select(r => this[r])
        where property.Type == "IFCPROPERTYSINGLEVALUE"
        select (TextOf(set.Arguments[2])!, property);

    /// <summary>Follows the wholes and the containing structures up to a storey.</summary>
    public string? StoreyOf(StepInstance instance)
    {
        for (var current = instance; current is not null; current = ParentOf(current))
            if (current.Type == "IFCBUILDINGSTOREY") return TextOf(current.Arguments[2]);
        return null;
    }

    public static string? TextOf(string argument) => argument == "$" ? null : argument[1..^1].Replace("''", "'");

    private StepInstance? ParentOf(StepInstance instance)
    {
        var reference = "#" + instance.Number;
        var containment = OfType("IFCRELCONTAINEDINSPATIALSTRUCTURE").FirstOrDefault(r => Split(r.Arguments[4]).Contains(reference));
        if (containment is not null) return this[containment.Arguments[5]];
        var whole = OfType("IFCRELAGGREGATES").FirstOrDefault(r => Split(r.Arguments[5]).Contains(reference));
        return whole is null ? null : this[whole.Arguments[4]];
    }

    private IEnumerable<StepInstance> OfType(string type) => _instances.Values.Where(i => i.Type == type);

    private static int NumberOf(string reference) => int.Parse(reference.TrimStart('#'), CultureInfo.InvariantCulture);

    /// <summary>Splits at the commas that stand neither in a text nor in inner parentheses.</summary>
    private static List<string> Split(string arguments)
    {
        if (arguments.StartsWith('(') && arguments.EndsWith(')')) arguments = arguments[1..^1];
        var parts = new List<string>();
        var (start, depth, isText) = (0, 0, false);
        for (var i = 0; i < arguments.Length; i++)
        {
            if (arguments[i] == '\'') isText = !isText;
            if (isText) continue;
            if (arguments[i] == '(') depth++;
            if (arguments[i] == ')') depth--;
            if (arguments[i] != ',' || depth > 0) continue;
            parts.Add(arguments[start..i]);
            start = i + 1;
        }
        parts.Add(arguments[start..]);
        return parts;
    }

    [GeneratedRegex(@"^#(\d+)= ?([A-Z0-9]+)(\(.*\));\s*$")]
    private static partial Regex Line();
}
