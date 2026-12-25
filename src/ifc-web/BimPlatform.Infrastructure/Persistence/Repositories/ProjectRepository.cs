using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class ProjectRepository : IProjectRepository
{
    private readonly BimPlatformDbContext _db;

    public ProjectRepository(BimPlatformDbContext db) => _db = db;

    public async Task<Project?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.Projects.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<ProjectOverview?> GetOverviewAsync(Guid id, Guid userId, CancellationToken ct = default)
        => await Overviews(_db.Projects.Where(p => p.Id == id), userId).FirstOrDefaultAsync(ct);

    public async Task<IReadOnlyList<ProjectOverview>> GetOverviewsAsync(Guid userId, bool includeOthers, CancellationToken ct = default)
        => await Overviews(_db.Projects
                .Where(p => includeOthers || p.Members.Any(m => m.UserId == userId))
                .OrderByDescending(p => p.CreatedAt), userId)
            .ToListAsync(ct);

    public async Task<Project> AddAsync(Project project, CancellationToken ct = default)
    {
        await _db.Projects.AddAsync(project, ct);
        await _db.SaveChangesAsync(ct);
        return project;
    }

    public async Task UpdateAsync(Project project, CancellationToken ct = default)
    {
        _db.Projects.Update(project);
        await _db.SaveChangesAsync(ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var project = await _db.Projects.FindAsync(new object[] { id }, ct);
        if (project is not null)
        {
            _db.Projects.Remove(project);
            await _db.SaveChangesAsync(ct);
        }
    }

    private static IQueryable<ProjectOverview> Overviews(IQueryable<Project> projects, Guid userId)
        => projects.AsNoTracking().Select(p => new ProjectOverview(
            p,
            p.Members.Where(m => m.UserId == userId).Select(m => (ProjectRole?)m.Role).FirstOrDefault(),
            p.IfcFiles.Count));
}
