namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>So many elements that a server that stores them in parts has stored some of them when it comes to the last ones.</summary>
internal static class ManyWalls
{
    public const int Count = 1200;
    private const int Late = 1100;

    /// <summary>The first wall, a late one or a property of the late one carries the mark.</summary>
    public static IfcFile With(ReadingMark mark, string place)
    {
        var file = new IfcFile();
        var storey = file.Storey("Level 1");
        var walls = new int[Count];
        for (var i = 0; i < Count; i++)
        {
            var isMarked = i == (place == "first element" ? 0 : Late);
            walls[i] = file.Element(IfcFile.NewGlobalId(), name: isMarked && place != "property" ? mark.Text : $"{Name(mark)} {i}", tag: i.ToString());
            file.Set(walls[i], "Set", file.Property("Number", $"IFCINTEGER({i})"),
                file.Property("Text", $"IFCLABEL('{(isMarked && place == "property" ? mark.Text : "text " + i)}')"));
        }
        file.Contain(storey, walls);
        return file;
    }

    /// <summary>The start of the names of the walls without the mark. It is unique for the file.</summary>
    public static string Name(ReadingMark mark) => "Wall " + mark.Key[ReadingMark.Prefix.Length..];
}
