using BimPlatform.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Infrastructure.Persistence;

public class BimPlatformDbContext : DbContext
{
    public BimPlatformDbContext(DbContextOptions<BimPlatformDbContext> options) : base(options) { }

    public DbSet<Project> Projects => Set<Project>();
    public DbSet<ProjectMember> ProjectMembers => Set<ProjectMember>();
    public DbSet<IfcFile> IfcFiles => Set<IfcFile>();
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
