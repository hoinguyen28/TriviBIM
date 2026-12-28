using BimPlatform.Infrastructure.Persistence;
using BimPlatform.Tests.Acceptance;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BimPlatform.Tests.Unit;

public sealed class ModelVersionsMigrationTests
{
    [Fact]
    public async Task Every_old_file_becomes_version_1_of_its_own_model_and_keeps_its_content()
    {
        await using var app = await TestApp.CreateAsync();
        await using var db = new BimPlatformDbContext(
            new DbContextOptionsBuilder<BimPlatformDbContext>().UseNpgsql(app.ConnectionString).Options);
        var migrator = db.GetService<IMigrator>();
        await migrator.MigrateAsync("ProjectMembers");
        var database = new Database(app.ConnectionString);
        await database.QueryAsync("""
            INSERT INTO "Projects" ("Id", "Name", "Description", "CreatedAt") VALUES ('22222222-2222-2222-2222-222222222222', 'P', '', now());
            INSERT INTO "IfcFiles" ("Id", "ProjectId", "OriginalFileName", "StoragePath", "SizeInBytes", "Status", "CreatedAt") VALUES
            ('aaaaaaaa-0000-0000-0000-000000000001', '22222222-2222-2222-2222-222222222222', 'Nhà.IFC', 'a', 5, 'Parsed', '2026-01-01'),
            ('aaaaaaaa-0000-0000-0000-000000000002', '22222222-2222-2222-2222-222222222222', 'NHÀ.ifc', 'b', 6, 'Failed', '2026-01-02'),
            ('aaaaaaaa-0000-0000-0000-000000000003', '22222222-2222-2222-2222-222222222222', '.ifc', 'c', 7, 'Uploaded', '2026-01-03');
            INSERT INTO "IfcModels" ("Id", "IfcFileId", "SchemaVersion", "ElementCount", "CreatedAt")
            VALUES (gen_random_uuid(), 'aaaaaaaa-0000-0000-0000-000000000001', 'IFC4', 3, now());
            """);

        await migrator.MigrateAsync();

        (await database.QueryAsync("""
            SELECT concat_ws('|', m."Name", m."NormalizedName", m."LastVersionNumber", v."Number", v."FileName", v."StoragePath", v."Status", c."ElementCount")
            FROM "Models" m JOIN "ModelVersions" v ON v."ModelId" = m."Id" LEFT JOIN "IfcModels" c ON c."VersionId" = v."Id" ORDER BY v."StoragePath"
            """)).Should().Equal(
            "Nhà|NHÀ|1|1|Nhà.IFC|a|Parsed|3",
            "NHÀ (aaaaaaaa-0000-0000-0000-000000000002)|NHÀ (AAAAAAAA-0000-0000-0000-000000000002)|1|1|NHÀ.ifc|b|Failed",
            "Model|MODEL|1|1|.ifc|c|Uploaded");
    }
}
