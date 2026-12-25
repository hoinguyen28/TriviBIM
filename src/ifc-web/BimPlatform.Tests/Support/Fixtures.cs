namespace BimPlatform.Tests.Support;

/// <summary>
/// Small house modelled in Revit 2024, without project data. V2 moves a window and a column, changes one wall
/// and one door type, raises a wall and replaces a window.
/// </summary>
public static class Fixtures
{
    public static string HouseV1 => PathOf("house-v1.ifc");
    public static string HouseV2 => PathOf("house-v2.ifc");
    public static string HouseV2Ifc4 => PathOf("house-v2-ifc4.ifc");

    private static string PathOf(string name) => Path.Combine(AppContext.BaseDirectory, "Fixtures", name);
}
