using BimPlatform.Infrastructure.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace BimPlatform.Tests.Unit;

public class MigrationTests
{
    [Fact]
    public void Every_model_change_has_a_migration()
    {
        using var db = new DesignTimeDbContextFactory().CreateDbContext([]);
        db.Database.HasPendingModelChanges().Should().BeFalse();
    }
}
