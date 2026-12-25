using BimPlatform.Infrastructure.Persistence;
using BimPlatform.Tests.Acceptance;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BimPlatform.Tests.Unit;

public sealed class ProjectMembersMigrationTests
{
    [Fact]
    public async Task Owner_with_an_account_becomes_the_manager_and_other_projects_stay()
    {
        await using var app = await TestApp.CreateAsync();
        await using var db = new BimPlatformDbContext(
            new DbContextOptionsBuilder<BimPlatformDbContext>().UseNpgsql(app.ConnectionString).Options);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("Accounts");
        var database = new Database(app.ConnectionString);
        await database.QueryAsync("""
            INSERT INTO "UserAccounts" ("Id", "Username", "NormalizedUsername", "DisplayName", "PasswordHash", "IsAdmin", "IsDisabled", "FailedSignIns", "CreatedAt")
            VALUES ('11111111-1111-1111-1111-11111111111a', 'owner', 'OWNER', 'Owner', 'x', false, false, 0, now());
            INSERT INTO "Projects" ("Id", "Name", "Description", "OwnerId", "CreatedAt") VALUES
            ('22222222-2222-2222-2222-222222222222', 'With account', '', '11111111-1111-1111-1111-11111111111A', now()),
            ('33333333-3333-3333-3333-333333333333', 'Old settings user', '', 'user-1', now());
            """);

        await migrator.MigrateAsync();

        (await database.QueryAsync("""SELECT concat_ws('|', "ProjectId", "UserId", "Role") FROM "ProjectMembers" """)).Should()
            .Equal("22222222-2222-2222-2222-222222222222|11111111-1111-1111-1111-11111111111a|4");
        (await database.QueryAsync("""SELECT count(*)::text FROM "Projects" """)).Should().Equal("2");
    }
}
