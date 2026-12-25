using System.Net;
using System.Text.Json;
using BimPlatform.Tests.Support;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The answers at the new addresses.</summary>
[Collection(A3Collection.Name)]
public sealed class FileTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A3.16")]
    public async Task A3_16_File_model_and_element_answers_keep_their_form()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var projectId = await manager.CreateProjectAsync();
        var fileId = await manager.UploadHouseAsync(projectId);

        var file = await ReadAsync($"/ifc-files/{fileId}");
        ExpectFields(file, "id", "projectId", "originalFileName", "sizeInBytes", "sizeHumanReadable", "status", "parseErrorMessage",
            "createdAt", "updatedAt");
        file.GetProperty("projectId").GetGuid().Should().Be(projectId);
        file.GetProperty("originalFileName").GetString().Should().Be("house.ifc");
        (await ReadAsync("/ifc-files")).EnumerateArray().Select(f => f.GetRawText()).Should().Equal(file.GetRawText());

        var model = await ReadAsync($"/ifc-files/{fileId}/model");
        ExpectFields(model, "id", "ifcFileId", "schemaVersion", "projectName", "siteName", "buildingName", "elementCount", "createdAt");
        model.GetProperty("ifcFileId").GetGuid().Should().Be(fileId);

        var item = (await ReadAsync($"/ifc-files/{fileId}/model/elements")).GetProperty("items")[0];
        ExpectFields(item, "id", "globalId", "name", "description", "elementType", "ifcType", "storeyName");
        var element = await ReadAsync($"/elements/{item.GetProperty("id").GetGuid()}");
        ExpectFields(element, "id", "globalId", "name", "description", "elementType", "ifcType", "storeyName", "boundingBox", "propertySets");
        element.GetProperty("globalId").GetString().Should().Be(item.GetProperty("globalId").GetString());

        async Task<JsonElement> ReadAsync(string tail) =>
            (await manager.GetAsync(ProjectCalls.PathOf(projectId, tail))).Expect(HttpStatusCode.OK, tail).Json;
    }

    [Fact, Trait("Rule", "A3.16")]
    public async Task A3_16_Download_returns_the_uploaded_bytes()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var projectId = await manager.CreateProjectAsync();
        var fileId = await manager.UploadHouseAsync(projectId);

        var uploaded = await File.ReadAllBytesAsync(Fixtures.HouseV1);
        using var response = await manager.Client.GetAsync(ProjectCalls.PathOf(projectId, $"/ifc-files/{fileId}/download"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var downloaded = await response.Content.ReadAsByteArrayAsync();
        downloaded.AsSpan().SequenceEqual(uploaded).Should().BeTrue();
        response.Content.Headers.ContentDisposition?.FileName?.Trim('"').Should().Be("house.ifc");
    }

    [Fact, Trait("Rule", "A3.16")]
    public async Task A3_16_Deleted_file_is_gone_and_the_other_file_stays()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var projectId = await manager.CreateProjectAsync();
        var kept = await manager.UploadSmallFileAsync(projectId);
        var deleted = await manager.UploadSmallFileAsync(projectId);

        (await manager.DeleteAsync(ProjectCalls.PathOf(projectId, $"/ifc-files/{deleted}"))).Expect(HttpStatusCode.NoContent, "delete");

        (await manager.GetAsync(ProjectCalls.PathOf(projectId, $"/ifc-files/{deleted}"))).ExpectProblem(HttpStatusCode.NotFound, "deleted");
        (await manager.DeleteAsync(ProjectCalls.PathOf(projectId, $"/ifc-files/{deleted}"))).ExpectProblem(HttpStatusCode.NotFound, "again");
        (await manager.GetAsync(ProjectCalls.PathOf(projectId, $"/ifc-files/{kept}/download"))).Expect(HttpStatusCode.OK, "kept");
    }

    private static void ExpectFields(JsonElement json, params string[] names) =>
        json.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo(names);
}
