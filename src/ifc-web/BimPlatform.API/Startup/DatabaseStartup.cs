using BimPlatform.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.API.Startup;

public static class DatabaseStartup
{
    public static async Task MigrateAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<BimPlatformDbContext>().Database;
        database.SetCommandTimeout(TimeSpan.FromMinutes(30));

        // MigrateAsync alone would create a missing database, so a mistyped name would start an empty system.
        await database.OpenConnectionAsync();
        await database.MigrateAsync();
        await scope.ServiceProvider.GetRequiredService<OldFileCompletion>().RunAsync();
    }
}
