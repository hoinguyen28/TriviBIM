using System.Net;
using System.Text.Json;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>Rules 3, 6 and 7: the model itself, the list and the deletion.</summary>
[Collection(A4Collection.Name)]
public sealed class ModelTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A4.3"), Trait("Rule", "A4.4")]
    public async Task A4_3_New_model_has_the_agreed_fields_and_no_version()
    {
        var manager = (await server.CastAsync()).ManagerSession;
        var projectId = await server.CreateProjectAsync(manager);

        var created = (await ModelClient.TryCreateAsync(manager, projectId, " \tArchitecture ")).Expect(HttpStatusCode.Created, "create").Json;

        ExpectModel(created, "Architecture", versionCount: 0);
        created.GetProperty("latestVersion").ValueKind.Should().Be(JsonValueKind.Null);
        created.GetProperty("createdAt").GetDateTimeOffset().Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
        var model = new ModelClient(manager, projectId, created.GetProperty("id").GetGuid());
        (await model.ReadAsync()).GetRawText().Should().Be(created.GetRawText());
        (await ModelClient.ListAsync(manager, projectId)).Single().GetRawText().Should().Be(created.GetRawText());
    }

    [Fact, Trait("Rule", "A4.3")]
    public async Task A4_3_Latest_version_is_the_one_with_the_highest_number()
    {
        var model = await server.NewModelAsync();
        var first = await model.UploadAndReadAsync(UploadBody.Small);
        var second = await model.UploadAndReadAsync(UploadBody.Small);
        await ExpectLatestAsync(second, 2);

        await model.DeleteVersionAsync(second);
        await ExpectLatestAsync(first, 1);

        await model.DeleteVersionAsync(first);
        var empty = await model.ReadAsync();
        empty.GetProperty("versionCount").GetInt32().Should().Be(0);
        empty.GetProperty("latestVersion").ValueKind.Should().Be(JsonValueKind.Null);

        async Task ExpectLatestAsync(Guid versionId, int count)
        {
            var version = (await model.ReadVersionAsync(versionId)).GetRawText();
            foreach (var json in new[] { await model.ReadAsync(), (await ModelClient.ListAsync(model.Caller, model.ProjectId)).Single() })
            {
                json.GetProperty("versionCount").GetInt32().Should().Be(count);
                json.GetProperty("latestVersion").GetRawText().Should().Be(version);
            }
        }
    }

    [Fact, Trait("Rule", "A4.6")]
    public async Task A4_6_List_is_ordered_by_name_without_regard_to_case()
    {
        var manager = (await server.CastAsync()).ManagerSession;
        var projectId = await server.CreateProjectAsync(manager);
        foreach (var name in new[] { "Delta", "beta", "Alpha", "gamma", "alpha 2", "Echo" })
            await ModelClient.CreateAsync(manager, projectId, name);

        (await ModelClient.ListAsync(manager, projectId)).Select(m => m.GetProperty("name").GetString())
            .Should().Equal("Alpha", "alpha 2", "beta", "Delta", "Echo", "gamma");
    }

    [Fact, Trait("Rule", "A4.7")]
    public async Task A4_7_Deleted_model_is_gone_with_its_versions_and_files_and_other_models_stay()
    {
        var other = await server.NewModelAsync();
        var content = IfcText.Small();
        var kept = await other.UploadAndReadAsync(UploadBody.Of(content));
        var files = StoredFiles.Remember(server.App);
        var model = await ModelClient.CreateAsync(other.Caller, other.ProjectId);
        // The equal content must not be shared in a way that takes the file of the other model away.
        var versions = new[] { await model.UploadAndReadAsync(UploadBody.Of(content)), await model.UploadAndReadAsync(UploadBody.Small) };
        files.New.Should().NotBeEmpty("otherwise the check of the files would prove nothing");

        (await model.TryDeleteAsync()).Expect(HttpStatusCode.NoContent, "delete").Body.Should().BeEmpty();

        (await model.TryReadAsync()).ExpectProblem(HttpStatusCode.NotFound, "deleted");
        (await model.TryDeleteAsync()).ExpectProblem(HttpStatusCode.NotFound, "delete again");
        (await model.Caller.GetAsync(model.PathOf("/versions"))).ExpectProblem(HttpStatusCode.NotFound, "the versions of a deleted model");
        foreach (var versionId in versions)
            (await model.TryReadVersionAsync(versionId, "/download")).ExpectProblem(HttpStatusCode.NotFound, "a deleted version");
        await files.ExpectNothingNewAsync("the model was deleted");
        (await other.DownloadAsync(kept)).Has(content).Should().BeTrue();
        (await ModelClient.ListAsync(other.Caller, other.ProjectId)).Should().HaveCount(1);
        (await other.Caller.ReadProjectAsync(other.ProjectId)).GetProperty("modelCount").GetInt32().Should().Be(1);
    }

    private static void ExpectModel(JsonElement model, string name, int versionCount)
    {
        model.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("id", "name", "versionCount", "latestVersion", "createdAt");
        model.GetProperty("name").GetString().Should().Be(name);
        model.GetProperty("versionCount").GetInt32().Should().Be(versionCount);
    }
}
