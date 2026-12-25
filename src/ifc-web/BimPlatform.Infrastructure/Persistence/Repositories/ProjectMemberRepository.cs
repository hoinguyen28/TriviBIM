using BimPlatform.Domain.Entities;
using BimPlatform.Domain.Enums;
using BimPlatform.Domain.Exceptions;
using BimPlatform.Domain.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace BimPlatform.Infrastructure.Persistence.Repositories;

public class ProjectMemberRepository(BimPlatformDbContext db) : IProjectMemberRepository
{
    public async Task<IReadOnlyList<ProjectMember>> GetAllAsync(Guid projectId, CancellationToken ct = default)
        => await db.ProjectMembers.AsNoTracking().Include(m => m.User)
            .Where(m => m.ProjectId == projectId)
            .OrderBy(m => m.User.NormalizedUsername)
            .ToListAsync(ct);

    public Task<ProjectMember?> GetAsync(Guid projectId, Guid userId, CancellationToken ct = default)
        => Find(projectId, userId).AsNoTracking().Include(m => m.User).FirstOrDefaultAsync(ct);

    public Task<ProjectRole?> GetRoleAsync(Guid projectId, Guid userId, CancellationToken ct = default)
        => Find(projectId, userId).Select(m => (ProjectRole?)m.Role).FirstOrDefaultAsync(ct);

    public async Task<bool> TryAddAsync(ProjectMember member, CancellationToken ct = default)
    {
        db.ProjectMembers.Add(member);
        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            // Accounts are never deleted, so the project went away while the request ran.
            throw new ProjectNotFoundException(member.ProjectId);
        }
    }

    public Task<MemberChangeResult> ChangeRoleAsync(Guid projectId, Guid userId, ProjectRole role, CancellationToken ct = default)
        => ChangeAsync(projectId, userId, staysManager: role == ProjectRole.Manager,
            member => member.ExecuteUpdateAsync(set => set.SetProperty(m => m.Role, role), ct), ct);

    public Task<MemberChangeResult> RemoveAsync(Guid projectId, Guid userId, CancellationToken ct = default)
        => ChangeAsync(projectId, userId, staysManager: false, member => member.ExecuteDeleteAsync(ct), ct);

    private async Task<MemberChangeResult> ChangeAsync(
        Guid projectId, Guid userId, bool staysManager, Func<IQueryable<ProjectMember>, Task<int>> change, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        // Two managers who remove each other change different member rows, so the project row puts the changes in order.
        await db.Database.ExecuteSqlAsync($"""SELECT 1 FROM "Projects" WHERE "Id" = {projectId} FOR UPDATE""", ct);

        var role = await GetRoleAsync(projectId, userId, ct);
        if (role is null)
            return MemberChangeResult.NotFound;
        if (role == ProjectRole.Manager && !staysManager && !await HasOtherManagerAsync(projectId, userId, ct))
            return MemberChangeResult.LastManager;

        await change(Find(projectId, userId));
        await transaction.CommitAsync(ct);
        return MemberChangeResult.Changed;
    }

    private Task<bool> HasOtherManagerAsync(Guid projectId, Guid userId, CancellationToken ct)
        => db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId != userId && m.Role == ProjectRole.Manager, ct);

    private IQueryable<ProjectMember> Find(Guid projectId, Guid userId)
        => db.ProjectMembers.Where(m => m.ProjectId == projectId && m.UserId == userId);
}
