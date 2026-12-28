using System.Security.Cryptography;
using BimPlatform.Infrastructure.Persistence;
using BimPlatform.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>
/// A database and storage folder as the server of A4 left them, each version in its own model. The names of the tables
/// are those of the finished migration of A4, so they do not change with later versions of the server.
/// </summary>
internal sealed class OldVersions(TestApp app)
{
    private const string LastMigrationOfA4 = "ModelVersions";

    private readonly Database _database = new(app.ConnectionString);
    private int _count;

    public Guid ProjectId { get; } = Guid.NewGuid();

    public async Task CreateDatabaseAsync()
    {
        await using (var db = new BimPlatformDbContext(new DbContextOptionsBuilder<BimPlatformDbContext>().UseNpgsql(app.ConnectionString).Options))
            await db.GetService<IMigrator>().MigrateAsync(LastMigrationOfA4);
        await _database.QueryAsync(
            $"""INSERT INTO "Projects" ("Id", "Name", "Description", "CreatedAt") VALUES ('{ProjectId}', 'Old', '', now())""");
    }

    /// <summary>The model gets the id of the version.</summary>
    public async Task<Guid> AddAsync(string status, byte[] content, string? message = null)
    {
        var (id, number) = (Guid.NewGuid(), ++_count);
        Directory.CreateDirectory(Path.Combine(app.StoragePath, "old"));
        await File.WriteAllBytesAsync(Path.Combine(app.StoragePath, "old", $"{number}.ifc"), content);
        await _database.QueryAsync($"""
            INSERT INTO "Models" ("Id", "ProjectId", "Name", "NormalizedName", "LastVersionNumber", "CreatedAt")
            VALUES ('{id}', '{ProjectId}', 'M{number}', 'M{number}', 1, now());
            INSERT INTO "ModelVersions" ("Id", "ModelId", "Number", "FileName", "StoragePath", "SizeInBytes", "Sha256", "Note", "Status", "ParseErrorMessage", "CreatedAt")
            VALUES ('{id}', '{id}', 1, 'old.ifc', 'old/{number}.ifc', {content.Length}, '{Convert.ToHexStringLower(SHA256.HashData(content))}', '',
                '{status}', {(message is null ? "NULL" : $"'{message}'")}, now());
            """);
        return id;
    }

    /// <summary>Content with one element, as after a reading that ended or was interrupted. Returns the id of the element.</summary>
    public async Task<Guid> AddContentAsync(Guid versionId, string globalId)
    {
        var (content, element) = (Guid.NewGuid(), Guid.NewGuid());
        await _database.QueryAsync($"""
            INSERT INTO "IfcModels" ("Id", "VersionId", "SchemaVersion", "ElementCount", "CreatedAt") VALUES ('{content}', '{versionId}', 'Ifc4', 1, now());
            INSERT INTO "IfcElements" ("Id", "ModelId", "GlobalId", "Name", "ElementType", "IfcType", "CreatedAt")
            VALUES ('{element}', '{content}', '{globalId}', 'Old', 'Wall', 'IFCWALL', now());
            INSERT INTO "PropertySets" ("Id", "ElementId", "SetName", "PropertyName", "Value", "DataType", "CreatedAt")
            VALUES ('{Guid.NewGuid()}', '{element}', 'Set', 'Name', 'old', 'string', now());
            """);
        return element;
    }
}
