using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>Rules 4 and 5: the name when creating and when renaming.</summary>
[Collection(A4Collection.Name)]
public sealed class ModelNameTests(ProjectServer server)
{
    public static TheoryData<string> Accepted => ["x", new string('n', 200), "  " + new string('n', 200) + "\t", "<b>&\"'/\\", "Kiến trúc 家"];

    public static TheoryData<string?> Refused => [null, "", " \t\n ", new string('n', 201), "nul\0name", "name\0"];

    [Theory, Trait("Rule", "A4.4"), Trait("Rule", "A4.5")]
    [MemberData(nameof(Accepted))]
    public async Task A4_4_Name_up_to_the_limit_is_stored_trimmed(string name)
    {
        var renamed = await server.NewModelAsync();

        var changed = (await renamed.TryRenameAsync(name)).Expect(HttpStatusCode.OK, "rename").Json;
        var created = await ModelClient.CreateAsync(renamed.Caller, await server.CreateProjectAsync(renamed.Caller), name);

        (await renamed.ReadAsync()).GetRawText().Should().Be(changed.GetRawText());
        foreach (var model in new[] { renamed, created })
            (await model.ReadAsync()).GetProperty("name").GetString().Should().Be(name.Trim());
    }

    [Theory, Trait("Rule", "A4.4"), Trait("Rule", "A4.5")]
    [MemberData(nameof(Refused))]
    public async Task A4_4_Wrong_name_is_422_and_changes_nothing(string? name)
    {
        var model = await server.NewModelAsync();
        var before = await ProjectSnapshot.TakeAsync(server, model.ProjectId);

        (await ModelClient.TryCreateAsync(model.Caller, model.ProjectId, name!)).ExpectFieldError("name", "create");
        (await model.TryRenameAsync(name)).ExpectFieldError("name", "rename");

        await before.ExpectUnchangedAsync();
    }

    [Theory, Trait("Rule", "A4.4"), Trait("Rule", "A4.5")]
    [InlineData("Structure", "Structure")]
    [InlineData("Structure", "sTRUCTURE")]
    [InlineData("Structure", "  structure ")]
    [InlineData("Kiến trúc", "KIẾN TRÚC")]
    public async Task A4_4_Existing_name_is_409_in_the_project_and_fine_in_another_one(string existing, string same)
    {
        var manager = (await server.CastAsync()).ManagerSession;
        var projectId = await server.CreateProjectAsync(manager);
        var first = await ModelClient.CreateAsync(manager, projectId, existing);
        var second = await ModelClient.CreateAsync(manager, projectId, "Other");
        var before = await ProjectSnapshot.TakeAsync(server, projectId);

        (await ModelClient.TryCreateAsync(manager, projectId, same)).ExpectProblem(HttpStatusCode.Conflict, "create");
        (await second.TryRenameAsync(same)).ExpectProblem(HttpStatusCode.Conflict, "rename");

        await before.ExpectUnchangedAsync();
        await ModelClient.CreateAsync(manager, await server.CreateProjectAsync(manager), same);
        (await first.TryDeleteAsync()).Expect(HttpStatusCode.NoContent, "delete");
        (await second.TryRenameAsync(same)).Expect(HttpStatusCode.OK, "the name is free again");
    }

    [Fact, Trait("Rule", "A4.5")]
    public async Task A4_5_Model_keeps_its_own_name_or_changes_only_the_case()
    {
        var manager = (await server.CastAsync()).ManagerSession;
        var model = await ModelClient.CreateAsync(manager, await server.CreateProjectAsync(manager), "Structure");
        var versionId = await model.UploadAndReadAsync(UploadBody.Small);

        foreach (var name in new[] { "Structure", "STRUCTURE", "Tragwerk" })
        {
            var changed = (await model.TryRenameAsync(name)).Expect(HttpStatusCode.OK, name).Json;
            changed.GetProperty("name").GetString().Should().Be(name);
            changed.GetProperty("versionCount").GetInt32().Should().Be(1);
            changed.GetProperty("latestVersion").GetProperty("id").GetGuid().Should().Be(versionId);
        }
    }

    [Theory, Trait("Rule", "A4.4"), Trait("Rule", "A4.5")]
    [InlineData(false)]
    [InlineData(true)]
    public async Task A4_4_Equal_names_at_once_give_one_model(bool holdWrites)
    {
        var model = await server.NewModelAsync();
        var second = await ModelClient.CreateAsync(model.Caller, model.ProjectId);
        for (var round = 0; round < (holdWrites ? 1 : 4); round++)
        {
            var name = ModelClient.NewName();
            Func<Task<ApiResponse>>[] requests =
            [
                () => ModelClient.TryCreateAsync(model.Caller, model.ProjectId, name),
                () => ModelClient.TryCreateAsync(model.Caller, model.ProjectId, name.ToUpperInvariant()),
                () => model.TryRenameAsync(name),
                () => second.TryRenameAsync(name.ToLowerInvariant()),
            ];

            var responses = holdWrites
                ? await HeldWrites.RunAsync(server.App, model.Id.ToString(), requests)
                : await Task.WhenAll(requests.Select(r => r()));

            var all = string.Join(" | ", responses.Select(r => r.ToString()));
            responses.Count(r => (int)r.Status < 300).Should().Be(1, "{0}", all);
            responses.Count(r => r.Status == HttpStatusCode.Conflict).Should().Be(3, "{0}", all);
            (await ModelClient.ListAsync(model.Caller, model.ProjectId))
                .Count(m => name.Equals(m.GetProperty("name").GetString(), StringComparison.OrdinalIgnoreCase)).Should().Be(1);
        }
    }
}
