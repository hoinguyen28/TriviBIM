using BimPlatform.Domain.Common;

namespace BimPlatform.Domain.Entities;

/// <summary>What was read from the file of a version.</summary>
public class IfcModel : BaseEntity
{
    public Guid VersionId { get; private set; }
    public string SchemaVersion { get; private set; } = default!;
    public string? ProjectName { get; private set; }
    public string? SiteName { get; private set; }
    public string? BuildingName { get; private set; }
    public int ElementCount { get; private set; }

    public ModelVersion Version { get; private set; } = default!;

    private readonly List<IfcElement> _elements = new();
    public IReadOnlyCollection<IfcElement> Elements => _elements.AsReadOnly();

    private IfcModel() { }

    public IfcModel(Guid versionId, string schemaVersion, string? projectName, string? siteName, string? buildingName)
    {
        VersionId = versionId;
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
