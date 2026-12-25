using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>Rules 8, 9, 11 and 12: the fields, the list and the deletion of a version.</summary>
[Collection(A4Collection.Name)]
public sealed class VersionTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A4.8"), Trait("Rule", "A4.9")]
    public async Task A4_8_Version_has_the_agreed_fields()
    {
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        var (_, engineer) = cast[Who.Engineer][1];
        var model = await ModelClient.CreateAsync(engineer, project.ProjectId);
        var body = UploadBody.House with { Note = "First" };

        var created = await model.UploadAsync(body);

        Expect(created);
        created.GetProperty("status").GetString().Should().BeOneOf("Uploaded", "Parsing", "Parsed");
        var versionId = created.GetProperty("id").GetGuid();
        await model.WaitForStatusAsync(versionId, "Parsed");
        var read = await model.ReadVersionAsync(versionId);
        Expect(read);
        read.GetProperty("parseErrorMessage").ValueKind.Should().Be(JsonValueKind.Null);
        (await model.ListVersionsAsync()).Single().GetRawText().Should().Be(read.GetRawText());

        void Expect(JsonElement version)
        {
            version.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("id", "modelId", "number", "fileName", "sizeInBytes",
                "sha256", "note", "status", "parseErrorMessage", "uploadedBy", "createdAt");
            version.GetProperty("modelId").GetGuid().Should().Be(model.Id);
            version.GetProperty("number").GetInt32().Should().Be(1);
            version.GetProperty("fileName").GetString().Should().Be("house.ifc");
            version.GetProperty("sizeInBytes").GetInt64().Should().Be(body.Content.Length);
            version.GetProperty("sha256").GetString().Should().Be(Convert.ToHexString(SHA256.HashData(body.Content)).ToLowerInvariant());
            version.GetProperty("note").GetString().Should().Be("First");
            version.GetProperty("createdAt").GetDateTimeOffset().Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromMinutes(1));
            var uploader = version.GetProperty("uploadedBy");
            uploader.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("userId", "displayName");
            uploader.GetProperty("userId").GetGuid().Should().Be(cast.Engineer.UserId);
            uploader.GetProperty("displayName").GetString().Should().Be(cast.Engineer.DisplayName);
        }
    }

    [Fact, Trait("Rule", "A4.8"), Trait("Rule", "A4.22")]
    public async Task A4_8_Version_that_cannot_be_read_is_Failed_with_a_message_and_has_no_content()
    {
        var model = await server.NewModelAsync();
        var file = IfcText.Unreadable();

        var versionId = await model.UploadAndReadAsync(UploadBody.Of(file), expectedStatus: "Failed");

        (await model.ReadVersionAsync(versionId)).GetProperty("parseErrorMessage").GetString().Should().NotBeNullOrWhiteSpace();
        foreach (var tail in new[] { "/content", "/content/elements" })
            (await model.TryReadVersionAsync(versionId, tail)).ExpectProblem(HttpStatusCode.NotFound, "failed");
        (await model.DownloadAsync(versionId)).Has(file).Should().BeTrue();
    }

    [Theory, Trait("Rule", "A4.8"), Trait("Rule", "A4.9")]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData("Wände verschoben, tầng 2 \U0001F3E0\nsecond line", false)]
    [InlineData("before the file", true)]
    [InlineData("1000", false)]
    public async Task A4_9_Note_is_optional_and_stored(string? note, bool noteComesFirst)
    {
        var model = await server.NewModelAsync();
        if (note == "1000") note = new string('n', 1000);

        var version = await model.UploadAsync(UploadBody.Small with { Note = note, NoteComesFirst = noteComesFirst });

        version.GetProperty("note").GetString().Should().Be(note ?? "");
        (await model.ListVersionsAsync()).Single().GetProperty("note").GetString().Should().Be(note ?? "");
    }

    [Theory, Trait("Rule", "A4.9"), Trait("Rule", "A4.10"), Trait("Rule", "A4.18")]
    [InlineData("too long", false)]
    [InlineData("too long", true)]
    [InlineData("nul\0note", false)]
    public async Task A4_9_Wrong_note_is_422_and_stores_nothing(string note, bool noteComesFirst)
    {
        var model = await server.NewModelAsync();
        var files = StoredFiles.Remember(server.App);
        if (note == "too long") note = new string('n', 1001);

        (await model.TryUploadAsync(UploadBody.Small with { Note = note, NoteComesFirst = noteComesFirst })).ExpectFieldError("note", "wrong");

        (await model.ListVersionsAsync()).Should().BeEmpty();
        await files.ExpectNothingNewAsync("refused");
    }

    [Fact, Trait("Rule", "A4.11"), Trait("Rule", "A4.12")]
    public async Task A4_12_Deleting_a_version_leaves_the_others_as_they_are_and_the_list_is_ordered()
    {
        var model = await server.NewModelAsync();
        var files = new Dictionary<int, byte[]>();
        var ids = new Dictionary<int, Guid>();
        for (var number = 1; number <= 4; number++)
        {
            files[number] = IfcText.WithWalls(number);
            ids[number] = await model.UploadAndReadAsync(UploadBody.Of(files[number]));
        }
        (await model.ListNumbersAsync()).Should().Equal(4, 3, 2, 1);
        var before = (await model.ListVersionsAsync()).Select(v => v.GetRawText()).ToList();

        (await model.TryDeleteVersionAsync(ids[2])).Expect(HttpStatusCode.NoContent, "delete").Body.Should().BeEmpty();

        (await model.ListVersionsAsync()).Select(v => v.GetRawText()).Should().Equal(before[0], before[1], before[3]);
        foreach (var number in new[] { 1, 3, 4 })
        {
            (await model.DownloadAsync(ids[number])).Has(files[number]).Should().BeTrue("version {0} stays", number);
            (await model.TryReadVersionAsync(ids[number], "/content")).Expect(HttpStatusCode.OK, "content")
                .Json.GetProperty("elementCount").GetInt32().Should().Be(number);
        }
    }
}
