using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rule 8: who may create a project. What a project looks like is in <see cref="ProjectTests"/>.</summary>
[Collection(A3Collection.Name)]
public sealed class ProjectCreationTests(ProjectServer server)
{
    private const string Projects = "/api/v1/projects";

    [Theory, Trait("Rule", "A3.8"), Trait("Rule", "A3.7")]
    [InlineData("""{"name":"Refused","description":""}""")]
    [InlineData("{}")]
    [InlineData("""{"name":" "}""")]
    [InlineData("""{"name":"nul\u0000name","description":"x"}""")]
    public async Task A3_8_Only_the_web_session_of_an_administrator_creates_a_project(string body)
    {
        var cast = await server.CastAsync();
        // The manager of the cast shows that the role in another project does not help.
        await cast.CreateProjectAsync();
        var before = (await cast.AdminSession.GetAsync(Projects)).Body;

        foreach (var (who, name, caller) in cast.Everybody.Where(c => c.Who != Who.AdminSession))
            (await caller.PostAsync(Projects, body))
                .ExpectProblem(who == Who.Nobody ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden, name);

        (await cast.AdminSession.GetAsync(Projects)).Body.Should().Be(before, "no project was created");
    }

    [Fact, Trait("Rule", "A3.8")]
    public async Task A3_8_Token_decides_when_an_administrator_cookie_comes_with_it()
    {
        var cast = await server.CastAsync();
        var before = (await cast.AdminSession.GetAsync(Projects)).Body;

        foreach (var account in new[] { cast.Viewer, server.Accounts.Root })
        {
            using var caller = server.Accounts.WithToken((await server.Accounts.IssueTokenAsync(account)).Token, cast.AdminSession.Cookie);
            (await caller.PostAsync(Projects, new { name = "Refused" })).ExpectProblem(HttpStatusCode.Forbidden, "it is a token");
        }

        (await cast.AdminSession.GetAsync(Projects)).Body.Should().Be(before, "no project was created");
    }

    [Fact, Trait("Rule", "A3.8"), Trait("Rule", "A3.6")]
    public async Task A3_8_Administrator_right_counts_from_the_next_request()
    {
        var (account, session) = await server.NewUserAsync();
        using var _1 = session;
        using var root = await server.Accounts.SignInAsRootAsync();

        foreach (var isAdmin in new[] { false, true, false })
        {
            (await AccountServer.UpdateAsync(root, account, isAdmin, isDisabled: false)).Expect(HttpStatusCode.OK, "set the right");
            (await session.PostAsync(Projects, new { name = "Changing right" }))
                .Expect(isAdmin ? HttpStatusCode.Created : HttpStatusCode.Forbidden, $"administrator: {isAdmin}");
        }
    }

    [Fact, Trait("Rule", "A3.8"), Trait("Rule", "A3.5"), Trait("Rule", "A3.15")]
    public async Task A3_8_Creator_is_a_member_like_any_other()
    {
        var (admin, session) = await server.NewUserAsync(isAdmin: true);
        var (manager, other) = await server.NewUserAsync();
        using var _1 = session;
        using var _2 = other;
        using var token = await server.TokenOfAsync(admin);
        var projectId = await session.CreateProjectAsync();

        (await token.ReadProjectAsync(projectId)).GetProperty("role").GetString().Should().Be("manager", "the token counts the membership");
        (await session.RemoveMemberAsync(projectId, admin)).ExpectProblem(HttpStatusCode.Conflict, "the creator is the last manager");
        await session.AddMemberAsync(projectId, manager, "manager");
        (await other.SetRoleAsync(projectId, admin, "viewer")).Expect(HttpStatusCode.OK, "another manager changes the role of the creator");
        (await token.PutAsync(ProjectCalls.PathOf(projectId), new { name = "Changed" })).ExpectProblem(HttpStatusCode.Forbidden, "now a viewer");
        (await other.RemoveMemberAsync(projectId, admin)).Expect(HttpStatusCode.NoContent, "remove the creator");

        (await token.GetAsync(ProjectCalls.PathOf(projectId))).ExpectProblem(HttpStatusCode.NotFound, "no member any more");
        (await other.ListRolesAsync(projectId)).Should().Equal(manager.Username + " manager");
    }
}
