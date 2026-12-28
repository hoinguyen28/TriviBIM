using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The answers about one file. Its addresses are now those of a version (A4).</summary>
[Collection(A3Collection.Name)]
public sealed class FileTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A3.16"), Trait("Rule", "A4.22"), Trait("Rule", "A5.12")]
    public async Task A3_16_Content_and_element_answers_keep_their_form()
    {
        var model = await server.NewModelAsync();
        var versionId = await model.UploadAndReadAsync(UploadBody.House);

        var content = await ReadAsync(model.PathOf(versionId, "/content"));
        ExpectFields(content, "id", "versionId", "schemaVersion", "projectName", "siteName", "buildingName", "elementCount", "createdAt");
        content.GetProperty("versionId").GetGuid().Should().Be(versionId);

        var item = (await ReadAsync(model.PathOf(versionId, "/content/elements"))).GetProperty("items")[0];
        ExpectFields(item, "id", "globalId", "name", "description", "elementType", "ifcType", "storeyName", "tag", "longName");
        var element = await ReadAsync(ProjectCalls.PathOf(model.ProjectId, $"/elements/{item.GetProperty("id").GetGuid()}"));
        ExpectFields(element, "id", "globalId", "name", "description", "elementType", "ifcType", "storeyName", "tag", "longName", "boundingBox", "propertySets");
        element.GetProperty("globalId").GetString().Should().Be(item.GetProperty("globalId").GetString());

        async Task<JsonElement> ReadAsync(string path) => (await model.Caller.GetAsync(path)).Expect(HttpStatusCode.OK, "read").Json;
    }

    [Fact, Trait("Rule", "A3.16"), Trait("Rule", "A4.13")]
    public async Task A3_16_Download_returns_the_uploaded_bytes()
    {
        var model = await server.NewModelAsync();
        var versionId = await model.UploadAndReadAsync(UploadBody.House);

        var file = await model.DownloadAsync(versionId);

        file.Has(UploadBody.House.Content).Should().BeTrue();
        file.Name.Should().Be("house.ifc");
    }

    [Fact, Trait("Rule", "A3.16"), Trait("Rule", "A4.12")]
    public async Task A3_16_Deleted_file_is_gone_and_the_other_file_stays()
    {
        var model = await server.NewModelAsync();
        var kept = await model.UploadAndReadAsync(UploadBody.Small);
        var deleted = await model.UploadAndReadAsync(UploadBody.Small);

        await model.DeleteVersionAsync(deleted);

        foreach (var tail in new[] { "", "/download", "/content", "/content/elements" })
            (await model.TryReadVersionAsync(deleted, tail)).ExpectProblem(HttpStatusCode.NotFound, "deleted");
        (await model.TryDeleteVersionAsync(deleted)).ExpectProblem(HttpStatusCode.NotFound, "again");
        (await model.TryReadVersionAsync(kept, "/download")).Expect(HttpStatusCode.OK, "kept");
    }

    private static void ExpectFields(JsonElement json, params string[] names) =>
        json.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(names);
}
