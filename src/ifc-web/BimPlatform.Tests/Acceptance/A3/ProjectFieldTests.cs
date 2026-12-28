using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The field rules of rule 8, for creating and for changing.</summary>
[Collection(A3Collection.Name)]
public sealed class ProjectFieldTests(ProjectServer server)
{
    // Two UTF-16 units, as rule A2 counts lengths.
    private const string Pair = "\U0001F3E0";

    public static TheoryData<string, string> Accepted => new()
    {
        { "x", "" },
        { new string('n', 200), new string('d', 1000) },
        { "  " + new string('n', 200) + "\t", "d" },
        { Repeat(Pair, 100), Repeat(Pair, 500) },
        { "line\nbreak \u00e9 \u5bb6", "<b>&\"'" },
    };

    public static TheoryData<string, string?, string?> Refused => new()
    {
        { "name", null, "d" },
        { "name", "", "d" },
        { "name", " \t\n ", "d" },
        { "name", new string('n', 201), "d" },
        { "name", Repeat(Pair, 100) + "n", "d" },
        { "name", "nul\0name", "d" },
        { "name", "name\0", "d" },
        { "description", "n", new string('d', 1001) },
        { "description", "n", Repeat(Pair, 500) + "d" },
        { "description", "n", "nul\0text" },
    };

    [Theory, Trait("Rule", "A3.8"), Trait("Rule", "A3.11")]
    [MemberData(nameof(Accepted))]
    public async Task A3_8_Names_and_descriptions_up_to_the_limits_are_stored(string name, string description)
    {
        var cast = await server.CastAsync();
        var (admin, manager) = (cast.AdminSession, cast.ManagerSession);

        var created = await admin.CreateProjectAsync(name, description);
        var changed = await server.CreateProjectAsync(manager, "Before", "Before");
        (await manager.PutAsync(ProjectCalls.PathOf(changed), new { name, description })).Expect(HttpStatusCode.NoContent, "change");

        foreach (var projectId in new[] { created, changed })
        {
            var project = await admin.ReadProjectAsync(projectId);
            project.GetProperty("name").GetString().Should().Be(name.Trim());
            project.GetProperty("description").GetString().Should().Be(description);
        }
    }

    [Theory, Trait("Rule", "A3.8"), Trait("Rule", "A3.11")]
    [MemberData(nameof(Refused))]
    public async Task A3_8_Wrong_field_is_422_and_changes_nothing(string field, string? name, string? description)
    {
        var cast = await server.CastAsync();
        var (admin, manager) = (cast.AdminSession, cast.ManagerSession);
        var projectId = await server.CreateProjectAsync(manager, "Before", "Before");
        var before = (await admin.GetAsync("/api/v1/projects")).Body;

        (await admin.PostAsync("/api/v1/projects", new { name, description })).ExpectFieldError(field, "create");
        (await manager.PutAsync(ProjectCalls.PathOf(projectId), new { name, description })).ExpectFieldError(field, "change");

        (await admin.GetAsync("/api/v1/projects")).Body.Should().Be(before);
    }

    [Theory, Trait("Rule", "A3.8"), Trait("Rule", "A3.9"), Trait("Rule", "A3.11")]
    [InlineData("""{"name":"Named"}""")]
    [InlineData("""{"name":"Named","description":null}""")]
    public async Task A3_9_Missing_description_is_an_empty_text(string body)
    {
        var cast = await server.CastAsync();
        var (admin, manager) = (cast.AdminSession, cast.ManagerSession);
        var projectId = await server.CreateProjectAsync(manager, "Before", "Before");

        var created = await admin.PostAsync("/api/v1/projects", body);
        (await manager.PutAsync(ProjectCalls.PathOf(projectId), body)).Expect(HttpStatusCode.NoContent, "change");

        created.Expect(HttpStatusCode.Created, "create").Json.GetProperty("description").GetString().Should().Be("");
        (await admin.ReadProjectAsync(projectId)).GetProperty("description").GetString().Should().Be("");
    }

    [Theory, Trait("Rule", "A3.8")]
    [InlineData("{}", 422)]
    [InlineData("""{"name":"\ud800"}""", 400, 422)]
    [InlineData("""{"name":7}""", 400, 422)]
    [InlineData("""{"name":["x"]}""", 400, 422)]
    [InlineData("[]", 400, 422)]
    [InlineData("null", 400, 422)]
    [InlineData("{ broken", 400)]
    [InlineData("", 400, 422)]
    public async Task A3_8_Body_of_the_wrong_form_is_a_client_error(string body, params int[] allowed)
    {
        var cast = await server.CastAsync();
        var (admin, manager) = (cast.AdminSession, cast.ManagerSession);
        var projectId = await server.CreateProjectAsync(manager, "Before", "Before");
        var before = (await admin.GetAsync("/api/v1/projects")).Body;

        foreach (var response in new[]
                 {
                     await admin.PostAsync("/api/v1/projects", body),
                     await manager.PutAsync(ProjectCalls.PathOf(projectId), body),
                 })
            ((int)response.Status).Should().BeOneOf(allowed, "{0}", response);

        (await admin.GetAsync("/api/v1/projects")).Body.Should().Be(before);
    }

    private static string Repeat(string text, int count) => string.Concat(Enumerable.Repeat(text, count));
}
