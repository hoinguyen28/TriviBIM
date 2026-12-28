using System.Text;
using BimPlatform.Domain.Common;

namespace BimPlatform.Domain.Entities;

/// <summary>One discipline of a project, for example "Structure". Its content is in the versions.</summary>
public class Model : BaseEntity
{
    public Guid ProjectId { get; private set; }
    public string Name { get; private set; } = default!;

    /// <summary>Unique in the project.</summary>
    public string NormalizedName { get; private set; } = default!;

    /// <summary>The highest number ever given, also when that version was deleted.</summary>
    public int LastVersionNumber { get; private set; }

    private readonly List<ModelVersion> _versions = new();
    public IReadOnlyCollection<ModelVersion> Versions => _versions.AsReadOnly();

    private Model() { }

    public Model(Guid projectId, string name)
    {
        ProjectId = projectId;
        Name = name;
        NormalizedName = Normalize(name);
    }

    // Accented letters have two spellings in Unicode that look the same.
    public static string Normalize(string name) => name.Normalize(NormalizationForm.FormC).ToUpperInvariant();

    public int TakeNextVersionNumber() => ++LastVersionNumber;
}
