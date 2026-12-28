namespace BimPlatform.Application.ModelVersions.Rules;

/// <summary>How much of the texts of an IFC file is kept.</summary>
public static class IfcTextLimits
{
    public const int Name = 500;
    public const int Description = 2000;
    public const int PropertyName = 256;
    public const int PropertyValue = 2000;
}
