using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace BimPlatform.Infrastructure.Persistence;

// Lets "dotnet ef" build migrations without the settings that the server requires at start.
public class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<BimPlatformDbContext>
{
    public BimPlatformDbContext CreateDbContext(string[] args)
        => new(new DbContextOptionsBuilder<BimPlatformDbContext>().UseNpgsql("Host=design-time").Options);
}
