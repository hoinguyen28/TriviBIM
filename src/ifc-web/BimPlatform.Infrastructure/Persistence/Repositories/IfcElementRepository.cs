using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class IfcElementRepository : IIfcElementRepository
{
    private readonly BimPlatformDbContext _db;

    public IfcElementRepository(BimPlatformDbContext db) => _db = db;

    public async Task<IfcElement?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.IfcElements.FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<IfcElement?> GetByGlobalIdAsync(Guid modelId, string globalId, CancellationToken ct = default)
        => await _db.IfcElements
            .FirstOrDefaultAsync(e => e.ModelId == modelId && EF.Property<string>(e, "GlobalId") == globalId, ct);

    public async Task<IfcElement?> GetInProjectAsync(Guid projectId, Guid id, CancellationToken ct = default)
        => await _db.IfcElements.Include(e => e.PropertySets)
            .FirstOrDefaultAsync(e => e.Id == id && e.Model.Version.Status == Domain.Enums.ModelVersionStatus.Parsed
                && e.Model.Version.Model.ProjectId == projectId, ct);

    public async Task<(IReadOnlyList<IfcElement> Items, int TotalCount)> GetByModelAsync(
        Guid modelId,
        string? typeFilter,
        string? storeyFilter,
        string? searchTerm,
        string? tag,
        string? globalId,
        int pageNumber,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = _db.IfcElements.Where(e => e.ModelId == modelId).AsQueryable();

        if (!string.IsNullOrWhiteSpace(globalId))
        {
            var gid = new Domain.ValueObjects.GlobalId(globalId);
            query = query.Where(e => e.GlobalId == gid);
        }

        if (!string.IsNullOrWhiteSpace(typeFilter))
            query = query.Where(e => e.ElementType == Enum.Parse<Domain.Enums.IfcElementType>(typeFilter, true));

        if (!string.IsNullOrWhiteSpace(storeyFilter))
            query = query.Where(e => e.StoreyName == storeyFilter);

        if (!string.IsNullOrWhiteSpace(searchTerm))
            query = query.Where(e => e.Name.Contains(searchTerm) ||
                                     (e.Description != null && e.Description.Contains(searchTerm)));

        if (tag is not null)
            query = query.Where(e => e.Tag == tag);

        var totalCount = await query.CountAsync(ct);
        var items = await query
            .OrderBy(e => e.Name)
            .ThenBy(e => e.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, totalCount);
    }

    public async Task AddRangeAsync(
        Guid modelId,
        IEnumerable<(IfcElement Element, IList<PropertySet> PropertySets)> items,
        CancellationToken ct = default)
    {
        _db.ChangeTracker.AutoDetectChangesEnabled = false;
        _db.Database.SetCommandTimeout(TimeSpan.FromMinutes(5));

        const int chunkSize = 500;

        foreach (var chunk in items.Chunk(chunkSize))
        {
            ct.ThrowIfCancellationRequested();

            // A deletion locks this row before the elements, so taking it first keeps the two from blocking each other.
            await using var transaction = await _db.Database.BeginTransactionAsync(ct);
            await _db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "IfcModels" WHERE "Id" = {modelId} FOR KEY SHARE""", ct);

            var elements = chunk.Select(x => x.Element).ToList();
            await _db.IfcElements.AddRangeAsync(elements, ct);
            await _db.SaveChangesAsync(ct);

            var propertySets = chunk.SelectMany(x => x.PropertySets).ToList();
            if (propertySets.Count > 0)
            {
                await _db.PropertySets.AddRangeAsync(propertySets, ct);
                await _db.SaveChangesAsync(ct);
            }
            await transaction.CommitAsync(ct);

            _db.ChangeTracker.Clear();
        }

        _db.ChangeTracker.AutoDetectChangesEnabled = true;
    }
}
