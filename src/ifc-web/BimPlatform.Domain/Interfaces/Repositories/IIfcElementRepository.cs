using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IIfcElementRepository
{
    Task<IfcElement?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IfcElement?> GetByGlobalIdAsync(Guid modelId, string globalId, CancellationToken ct = default);
    /// <summary>With its property sets.</summary>
    Task<IfcElement?> GetInProjectAsync(Guid projectId, Guid id, CancellationToken ct = default);
    Task<(IReadOnlyList<IfcElement> Items, int TotalCount)> GetByModelAsync(
        Guid modelId,
        string? typeFilter,
        string? storeyFilter,
        string? searchTerm,
        string? tag,
        string? globalId,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default);
    Task AddRangeAsync(Guid modelId, IEnumerable<(IfcElement Element, IList<PropertySet> PropertySets)> items, CancellationToken ct = default);
}
