using System.Net;
using System.Security.Cryptography;
using BimPlatform.Infrastructure.Persistence;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>The rules for models and versions also hold for those made from files of the time before A4.</summary>
public sealed class ReviewMigratedFilesTests
{
    private const string ProjectId = "22222222-2222-2222-2222-222222222222";
    private const string FileId = "aaaaaaaa-0000-0000-0000-000000000001";

    [Fact, Trait("Rule", "A4.4")]
    public async Task A4_4_Name_of_a_migrated_model_is_taken()
    {
        await using var app = await TestApp.CreateAsync();
        using var root = await StartWithOldFileAsync(app, "Straße.ifc", IfcText.Small());
        (await ModelClient.ListAsync(root, Guid.Parse(ProjectId))).Single().GetProperty("name").GetString().Should().Be("Straße");

        (await ModelClient.TryCreateAsync(root, Guid.Parse(ProjectId), "Straße")).ExpectProblem(HttpStatusCode.Conflict, "the name exists");
    }

    [Fact, Trait("Rule", "A4.17"), Trait("Rule", "A4.8")]
    public async Task A4_17_Content_of_a_migrated_version_is_known()
    {
        await using var app = await TestApp.CreateAsync();
        var content = IfcText.Small();
        using var root = await StartWithOldFileAsync(app, "old.ifc", content);
        var model = new ModelClient(root, Guid.Parse(ProjectId), Guid.Parse(FileId));
        (await model.DownloadAsync(Guid.Parse(FileId))).Has(content).Should().BeTrue("setup: the old file is there");

        var again = await model.TryUploadAsync(UploadBody.Of(content));
        var sha256 = (await model.ListVersionsAsync()).Single(v => v.GetProperty("number").GetInt32() == 1).GetProperty("sha256").GetString();

        again.ExpectProblem(HttpStatusCode.Conflict, "the same content as the version with the highest number");
        sha256.Should().Be(Convert.ToHexStringLower(SHA256.HashData(content)));
    }

    /// <summary>A database and storage folder as the server before A4 left them, then the present server on them.</summary>
    private static async Task<ApiCaller> StartWithOldFileAsync(TestApp app, string fileName, byte[] content)
    {
        await using (var db = new BimPlatformDbContext(new DbContextOptionsBuilder<BimPlatformDbContext>().UseNpgsql(app.ConnectionString).Options))
            await db.GetService<IMigrator>().MigrateAsync("ProjectMembers");
        Directory.CreateDirectory(Path.Combine(app.StoragePath, "old"));
        await File.WriteAllBytesAsync(Path.Combine(app.StoragePath, "old", "1.ifc"), content);
        await new Database(app.ConnectionString).QueryAsync($"""
            INSERT INTO "Projects" ("Id", "Name", "Description", "CreatedAt") VALUES ('{ProjectId}', 'P', '', now());
            INSERT INTO "IfcFiles" ("Id", "ProjectId", "OriginalFileName", "StoragePath", "SizeInBytes", "Status", "CreatedAt")
            VALUES ('{FileId}', '{ProjectId}', '{fileName}', 'old/1.ifc', {content.Length}, 'Parsed', now());
            """);
        await AccountServer.CreateAdminAsync(app, AccountServer.RootName, AccountServer.RootPassword);
        app.Start();
        var caller = new ApiCaller(app.CreateClient());
        (await caller.PostAsync("/api/v1/auth/login", new { username = AccountServer.RootName, password = AccountServer.RootPassword }))
            .Expect(HttpStatusCode.OK, "setup: sign in");
        return caller;
    }
}
