using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Creating, listing, changing and deleting projects.</summary>
[Collection(A3Collection.Name)]
public sealed class ProjectTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A3.8"), Trait("Rule", "A3.9")]
    public async Task A3_8_Every_signed_in_user_creates_a_project_and_becomes_its_manager()
    {
        var (user, session) = await server.NewUserAsync();
        using var _1 = session;
        using var token = await server.TokenOfAsync(user);

        foreach (var caller in new[] { session, token })
        {
            var response = await caller.PostAsync("/api/v1/projects", new { name = "  Caf\u00e9  ", description = "Text" });

            var project = response.Expect(HttpStatusCode.Created, "create").Json;
            ExpectProject(project, "Caf\u00e9", "Text", "manager", modelCount: 0);
            var projectId = project.GetProperty("id").GetGuid();
            ExpectProject(await caller.ReadProjectAsync(projectId), "Caf\u00e9", "Text", "manager", modelCount: 0);
            (await caller.ListRolesAsync(projectId)).Should().Equal(user.Username + " manager");
        }
    }

    [Fact, Trait("Rule", "A3.8")]
    public async Task A3_8_Creating_and_listing_need_a_sign_in()
    {
        using var anonymous = server.Accounts.Anonymous();

        (await anonymous.PostAsync("/api/v1/projects", new { name = "x" })).ExpectProblem(HttpStatusCode.Unauthorized, "create");
        (await anonymous.GetAsync("/api/v1/projects")).ExpectProblem(HttpStatusCode.Unauthorized, "list");
    }

    [Fact, Trait("Rule", "A3.9")]
    public async Task A3_9_Project_shows_the_role_of_the_caller_and_the_number_of_models()
    {
        var (_, manager) = await server.NewUserAsync();
        var (member, session) = await server.NewUserAsync();
        using var _1 = manager;
        using var _2 = session;
        var projectId = await manager.CreateProjectAsync("Counted", "Two models");
        var model = await ModelClient.CreateAsync(manager, projectId);
        await ModelClient.CreateAsync(manager, projectId);
        foreach (var _ in new[] { 1, 2, 3 })
            await model.UploadAsync(UploadBody.Small);
        await manager.AddMemberAsync(projectId, member, "checker");

        ExpectProject(await manager.ReadProjectAsync(projectId), "Counted", "Two models", "manager", modelCount: 2);
        ExpectProject(await session.ReadProjectAsync(projectId), "Counted", "Two models", "checker", modelCount: 2);
        ExpectProject((await session.ListProjectsAsync()).Single(), "Counted", "Two models", "checker", modelCount: 2);
        using var root = await server.Accounts.SignInAsRootAsync();
        ExpectProject(await root.ReadProjectAsync(projectId), "Counted", "Two models", "manager", modelCount: 2);
    }

    [Fact, Trait("Rule", "A3.10")]
    public async Task A3_10_List_has_the_projects_of_the_caller_newest_first()
    {
        var (_, manager) = await server.NewUserAsync();
        var (member, session) = await server.NewUserAsync();
        using var _1 = manager;
        using var _2 = session;
        var first = await manager.CreateProjectAsync("b");
        var second = await session.CreateProjectAsync("c");
        await manager.CreateProjectAsync("not for the member");
        var third = await manager.CreateProjectAsync("a");
        await manager.AddMemberAsync(third, member, "viewer");
        await manager.AddMemberAsync(first, member, "engineer");

        var projects = await session.ListProjectsAsync();

        projects.Select(p => (p.GetProperty("id").GetGuid(), p.GetProperty("role").GetString()))
            .Should().Equal((third, "viewer"), (second, "manager"), (first, "engineer"));
    }

    [Fact, Trait("Rule", "A3.10")]
    public async Task A3_10_List_of_a_user_without_projects_is_empty()
    {
        var (_, session) = await server.NewUserAsync();
        using var _1 = session;

        (await session.ListProjectsAsync()).Should().BeEmpty();
    }

    [Fact, Trait("Rule", "A3.11")]
    public async Task A3_11_Change_is_stored()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var projectId = await manager.CreateProjectAsync("Before", "Before");

        (await manager.PutAsync(ProjectCalls.PathOf(projectId), new { name = " After ", description = "New" }))
            .Expect(HttpStatusCode.NoContent, "change").Body.Should().BeEmpty();

        var project = await manager.ReadProjectAsync(projectId);
        ExpectProject(project, "After", "New", "manager", modelCount: 0);
        project.GetProperty("updatedAt").GetDateTimeOffset().Should().BeOnOrAfter(project.GetProperty("createdAt").GetDateTimeOffset());
    }

    private static void ExpectProject(JsonElement project, string name, string description, string role, int modelCount)
    {
        project.EnumerateObject().Select(p => p.Name).Should()
            .BeEquivalentTo("id", "name", "description", "role", "modelCount", "createdAt", "updatedAt");
        project.GetProperty("name").GetString().Should().Be(name);
        project.GetProperty("description").GetString().Should().Be(description);
        project.GetProperty("role").GetString().Should().Be(role);
        project.GetProperty("modelCount").GetInt32().Should().Be(modelCount);
    }
}
