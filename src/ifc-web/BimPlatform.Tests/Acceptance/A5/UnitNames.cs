namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>The texts that rule 19 fixes. For every other unit the server answers null or something that is not in this list.</summary>
internal static class UnitNames
{
    public static readonly IReadOnlySet<string> Agreed = new HashSet<string>
    {
        "mm", "cm", "dm", "m", "km", "mm²", "cm²", "dm²", "m²", "km²", "mm³", "cm³", "dm³", "m³", "km³",
        "rad", "°", "g", "kg", "t", "s", "in", "ft", "in²", "ft²", "in³", "ft³",
    };
}
