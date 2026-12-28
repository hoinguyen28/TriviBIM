using BimPlatform.Domain.Enums;

namespace BimPlatform.Application.ModelVersions.Rules;

public static class IfcElementTypes
{
    public static IfcElementType Of(string ifcType) => ifcType.ToUpperInvariant() switch
    {
        "IFCWALL" or "IFCWALLSTANDARDCASE" => IfcElementType.Wall,
        "IFCDOOR" => IfcElementType.Door,
        "IFCWINDOW" => IfcElementType.Window,
        "IFCSLAB" => IfcElementType.Slab,
        "IFCCOLUMN" => IfcElementType.Column,
        "IFCBEAM" => IfcElementType.Beam,
        "IFCSTAIR" or "IFCSTAIRFLIGHT" => IfcElementType.Stair,
        "IFCRAILING" => IfcElementType.Railing,
        "IFCSPACE" => IfcElementType.Space,
        "IFCROOF" => IfcElementType.Roof,
        "IFCCOVERING" => IfcElementType.Covering,
        "IFCFURNITURE" => IfcElementType.Furniture,
        "IFCOPENINGELEMENT" => IfcElementType.Opening,
        _ => IfcElementType.Other
    };
}
