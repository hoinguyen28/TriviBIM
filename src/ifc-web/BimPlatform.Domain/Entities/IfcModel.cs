using BimPlatform.Domain.Common;

namespace BimPlatform.Domain.Entities;

public class IfcModel : BaseEntity
{
    public Guid IfcFileId { get; private set; }
    public string SchemaVersion { get; private set; } = default!;
    public string? ProjectName { get; private set; }
    public string? SiteName { get; private set; }
    public string? BuildingName { get; private set; }
    public int ElementCount { get; private set; }

    public IfcFile IfcFile { get; private set; } = default!;

    private readonly List<IfcElement> _elements = new();
    public IReadOnlyCollection<IfcElement> Elements => _elements.AsReadOnly();

    private IfcModel() { }

    public IfcModel(Guid ifcFileId, string schemaVersion, string? projectName, string? siteName, string? buildingName)
    {
        IfcFileId = ifcFileId;
        SchemaVersion = schemaVersion;
        ProjectName = projectName;
        SiteName = siteName;
        BuildingName = buildingName;
    }

    public void SetElementCount(int count)
    {
        ElementCount = count;
        SetUpdated();
    }
}
