using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Reads a file that has the same text at every place where a text can stand.</summary>
internal static class TextPlaces
{
    public static async Task<Dictionary<string, string?>> ReadAsync(ProjectServer server, string encoded)
    {
        var file = new IfcFile();
        var (wallId, roomId) = (IfcFile.NewGlobalId(), IfcFile.NewGlobalId());
        var (project, site, building, storey) = (file.Project(encoded), file.Site(encoded), file.Building(encoded), file.Storey(encoded));
        file.Aggregate(project, site);
        file.Aggregate(site, building);
        file.Aggregate(building, storey);
        var wall = file.Element(wallId, name: encoded, tag: encoded, description: encoded);
        file.Contain(storey, wall);
        file.Space(roomId, encoded, encoded);
        file.Set(wall, encoded, file.Property(encoded, $"IFCTEXT('{encoded}')"));

        var content = await VersionContent.ReadAsync(server, file);

        var (info, element, room) = (await content.InfoAsync(), await content.DetailAsync(wallId), await content.DetailAsync(roomId));
        var property = VersionContent.PropertiesOf(element).Single();
        return new Dictionary<string, string?>
        {
            ["project"] = info.GetProperty("projectName").GetString(),
            ["site"] = info.GetProperty("siteName").GetString(),
            ["building"] = info.GetProperty("buildingName").GetString(),
            ["name"] = element.GetProperty("name").GetString(),
            ["description"] = element.GetProperty("description").GetString(),
            ["tag"] = element.Text("tag"),
            ["storey"] = element.GetProperty("storeyName").GetString(),
            ["room name"] = room.GetProperty("name").GetString(),
            ["long name"] = room.Text("longName"),
            ["set"] = property.Set,
            ["property"] = property.Name,
            [Value] = property.Value,
        };
    }

    public const string Value = "value";
}
