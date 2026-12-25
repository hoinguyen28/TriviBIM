using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class IfcFileRepository : IIfcFileRepository
{
    private readonly BimPlatformDbContext _db;

    public IfcFileRepository(BimPlatformDbContext db) => _db = db;

    public async Task<IfcFile?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => await _db.IfcFiles.FirstOrDefaultAsync(f => f.Id == id, ct);

    public async Task<IfcFile?> GetInProjectAsync(Guid projectId, Guid id, CancellationToken ct = default)
        => await _db.IfcFiles.FirstOrDefaultAsync(f => f.Id == id && f.ProjectId == projectId, ct);

    public async Task<IReadOnlyList<IfcFile>> GetByProjectAsync(Guid projectId, CancellationToken ct = default)
        => await _db.IfcFiles
            .Where(f => f.ProjectId == projectId)
            .OrderByDescending(f => f.CreatedAt)
            .ToListAsync(ct);

    public async Task<IfcFile> AddAsync(IfcFile file, CancellationToken ct = default)
    {
        await _db.IfcFiles.AddAsync(file, ct);
        try
        {
            await _db.SaveChangesAsync(ct);
            return file;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new ProjectNotFoundException(file.ProjectId);
        }
    }

    public async Task UpdateAsync(IfcFile file, CancellationToken ct = default)
    {
        _db.IfcFiles.Update(file);
        await _db.SaveChangesAsync(ct);
    }

    public async Task<bool> TryDeleteAsync(Guid id, CancellationToken ct = default)
        => await _db.IfcFiles.Where(f => f.Id == id).ExecuteDeleteAsync(ct) > 0;
}
