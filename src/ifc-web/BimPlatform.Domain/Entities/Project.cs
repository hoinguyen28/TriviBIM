using BimPlatform.Domain.Common;

namespace BimPlatform.Domain.Entities;

public class Project : BaseEntity
{
    public string Name { get; private set; } = default!;
    public string Description { get; private set; } = string.Empty;
    public string OwnerId { get; private set; } = default!;

    private readonly List<IfcFile> _ifcFiles = new();
    public IReadOnlyCollection<IfcFile> IfcFiles => _ifcFiles.AsReadOnly();

    private Project() { }

    public Project(string name, string description, string ownerId)
    {
        Name = name;
        Description = description;
        OwnerId = ownerId;
    }

    public void UpdateDetails(string name, string description)
    {
        Name = name;
        Description = description;
        SetUpdated();
    }

    public void AddIfcFile(IfcFile file) => _ifcFiles.Add(file);
}
