using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>Rules 12 and 19 when the storage folder, for example a network share, is away for a moment.</summary>
public sealed class ReviewStorageOutageTests(ProjectServer server) : IClassFixture<ProjectServer>
{
    [Fact, Trait("Rule", "A4.12"), Trait("Rule", "A4.19")]
    public async Task A4_12_File_of_a_version_deleted_while_the_storage_was_away_goes_when_it_is_back()
    {
        var model = await server.NewModelAsync();
        var files = StoredFiles.Remember(server.App);
        var versionId = await model.UploadAndReadAsync(UploadBody.Small);
        var away = server.App.StoragePath + ".away";

        Directory.Move(server.App.StoragePath, away);
        try
        {
            await model.DeleteVersionAsync(versionId);
            await Task.Delay(TimeSpan.FromSeconds(3));
        }
        finally
        {
            if (Directory.Exists(server.App.StoragePath)) Directory.Delete(server.App.StoragePath, recursive: true);
            Directory.Move(away, server.App.StoragePath);
        }

        await files.ExpectNothingNewAsync("the version was deleted and the storage is back", TimeSpan.FromSeconds(75));
    }
}
