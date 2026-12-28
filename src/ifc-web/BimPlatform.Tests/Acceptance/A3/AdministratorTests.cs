using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rule 5: the web session of an administrator, compared with the token of the same account.</summary>
[Collection(A3Collection.Name)]
public sealed class AdministratorTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A3.5")]
    public async Task A3_5_Membership_decides_for_the_token_and_the_administrator_right_for_the_session()
    {
        var (_, manager) = await server.NewUserAsync();
        var (admin, session) = await server.NewUserAsync(isAdmin: true);
        using var _1 = manager;
        using var _2 = session;
        using var token = await server.TokenOfAsync(admin);
        var projectId = await server.CreateProjectAsync(manager);
        var change = new { name = "Changed", description = "" };

        (await token.GetAsync(ProjectCalls.PathOf(projectId))).ExpectProblem(HttpStatusCode.NotFound, "token, no member");
        await manager.AddMemberAsync(projectId, admin, "viewer");
        (await token.ReadProjectAsync(projectId)).GetProperty("role").GetString().Should().Be("viewer");
        (await token.PutAsync(ProjectCalls.PathOf(projectId), change)).ExpectProblem(HttpStatusCode.Forbidden, "token of a viewer");
        (await session.PutAsync(ProjectCalls.PathOf(projectId), change)).Expect(HttpStatusCode.NoContent, "session of an administrator");
        (await manager.SetRoleAsync(projectId, admin, "manager")).Expect(HttpStatusCode.OK, "promote");
        (await token.PutAsync(ProjectCalls.PathOf(projectId), change)).Expect(HttpStatusCode.NoContent, "token of a manager");
    }

    [Fact, Trait("Rule", "A3.5"), Trait("Rule", "A3.13")]
    public async Task A3_5_Administrator_can_become_a_member_and_then_the_token_works()
    {
        var (_, manager) = await server.NewUserAsync();
        var (admin, session) = await server.NewUserAsync(isAdmin: true);
        using var _1 = manager;
        using var _2 = session;
        using var token = await server.TokenOfAsync(admin);
        var projectId = await server.CreateProjectAsync(manager);

        await session.AddMemberAsync(projectId, admin, "engineer");

        (await token.ReadProjectAsync(projectId)).GetProperty("role").GetString().Should().Be("engineer");
    }

    [Fact, Trait("Rule", "A3.5"), Trait("Rule", "A3.9"), Trait("Rule", "A3.10")]
    public async Task A3_10_Session_lists_all_projects_and_the_token_only_the_own_ones()
    {
        var (_, manager) = await server.NewUserAsync();
        var (admin, session) = await server.NewUserAsync(isAdmin: true);
        using var _1 = manager;
        using var _2 = session;
        using var token = await server.TokenOfAsync(admin);
        var foreign = await server.CreateProjectAsync(manager);
        var own = await session.CreateProjectAsync();

        var all = await session.ListProjectsAsync();

        all.Select(p => p.GetProperty("id").GetGuid()).Take(2).Should().Equal([own, foreign], "newest first");
        all.Single(p => p.GetProperty("id").GetGuid() == foreign).GetProperty("role").GetString().Should().Be("manager");
        (await token.ListProjectsAsync()).Select(p => p.GetProperty("id").GetGuid()).Should().Equal(own);
        (await session.ListMembersAsync(foreign)).Should().HaveCount(1, "reading does not make the administrator a member");
    }
}
