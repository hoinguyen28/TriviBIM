using BimPlatform.Domain.Common;
using BimPlatform.Domain.Enums;

namespace BimPlatform.Domain.Entities;

public class Project : BaseEntity
{
    public string Name { get; private set; } = default!;
    public string Description { get; private set; } = string.Empty;

    private readonly List<IfcFile> _ifcFiles = new();
    public IReadOnlyCollection<IfcFile> IfcFiles => _ifcFiles.AsReadOnly();

    private readonly List<ProjectMember> _members = new();
    public IReadOnlyCollection<ProjectMember> Members => _members.AsReadOnly();

    private Project() { }

    public Project(string name, string description, Guid managerId)
    {
        Name = name;
        Description = description;
        _members.Add(new ProjectMember(Id, managerId, ProjectRole.Manager));
    }

    public void UpdateDetails(string name, string description)
    {
        Name = name;
        Description = description;
        SetUpdated();
    }

    public void AddIfcFile(IfcFile file) => _ifcFiles.Add(file);
}
