using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence;

public class BimPlatformDbContext : DbContext
{
    public BimPlatformDbContext(DbContextOptions<BimPlatformDbContext> options) : base(options) { }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<Model> Models => Set<Model>();
    public DbSet<ModelVersion> ModelVersions => Set<ModelVersion>();
    public DbSet<ParseJob> ParseJobs => Set<ParseJob>();
    public DbSet<UnusedFile> UnusedFiles => Set<UnusedFile>();
    public DbSet<IfcModel> IfcModels => Set<IfcModel>();
    public DbSet<IfcElement> IfcElements => Set<IfcElement>();
    public DbSet<PropertySet> PropertySets => Set<PropertySet>();

    public DbSet<UserAccount> UserAccounts => Set<UserAccount>();
    public DbSet<SignIn> SignIns => Set<SignIn>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(BimPlatformDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
