using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rule 6: the same session and token before and after a change.</summary>
[Collection(A3Collection.Name)]
public sealed class RightsChangeTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A3.6")]
    public async Task A3_6_Role_change_and_removal_count_from_the_next_request()
    {
        var (_, manager) = await server.NewUserAsync();
        var (member, session) = await server.NewUserAsync();
        using var _1 = manager;
        using var _2 = session;
        using var token = await server.TokenOfAsync(member);
        var projectId = await server.CreateProjectAsync(manager);
        await ExpectAsync(HttpStatusCode.NotFound, HttpStatusCode.NotFound, null);

        await manager.AddMemberAsync(projectId, member, "viewer");
        await ExpectAsync(HttpStatusCode.OK, HttpStatusCode.Forbidden, "viewer");
        (await manager.SetRoleAsync(projectId, member, "manager")).Expect(HttpStatusCode.OK, "promote");
        await ExpectAsync(HttpStatusCode.OK, HttpStatusCode.NoContent, "manager");
        (await manager.SetRoleAsync(projectId, member, "checker")).Expect(HttpStatusCode.OK, "demote");
        await ExpectAsync(HttpStatusCode.OK, HttpStatusCode.Forbidden, "checker");
        (await manager.RemoveMemberAsync(projectId, member)).Expect(HttpStatusCode.NoContent, "remove");
        await ExpectAsync(HttpStatusCode.NotFound, HttpStatusCode.NotFound, null);

        async Task ExpectAsync(HttpStatusCode read, HttpStatusCode change, string? role)
        {
            foreach (var caller in new[] { session, token })
            {
                var answer = (await caller.GetAsync(ProjectCalls.PathOf(projectId))).Expect(read, $"read as {role ?? "outsider"}");
                if (role is not null) answer.Json.GetProperty("role").GetString().Should().Be(role);
                (await caller.PutAsync(ProjectCalls.PathOf(projectId), new { name = "Changed", description = "" }))
                    .Expect(change, $"change as {role ?? "outsider"}");
                (await caller.ListProjectsAsync()).Should().HaveCount(role is null ? 0 : 1);
            }
        }
    }

    [Fact, Trait("Rule", "A3.6")]
    public async Task A3_6_Administrator_right_counts_from_the_next_request()
    {
        var (_, manager) = await server.NewUserAsync();
        var (account, session) = await server.NewUserAsync();
        using var _1 = manager;
        using var _2 = session;
        using var token = await server.TokenOfAsync(account);
        using var root = await server.Accounts.SignInAsRootAsync();
        var projectId = await server.CreateProjectAsync(manager);

        foreach (var isAdmin in new[] { false, true, false })
        {
            (await AccountServer.UpdateAsync(root, account, isAdmin, isDisabled: false)).Expect(HttpStatusCode.OK, "set the right");
            (await session.GetAsync(ProjectCalls.PathOf(projectId)))
                .Expect(isAdmin ? HttpStatusCode.OK : HttpStatusCode.NotFound, $"session, administrator: {isAdmin}");
            (await session.ListProjectsAsync()).Any(p => p.GetProperty("id").GetGuid() == projectId).Should().Be(isAdmin);
            (await token.GetAsync(ProjectCalls.PathOf(projectId))).Expect(HttpStatusCode.NotFound, $"token, administrator: {isAdmin}");
        }
    }
}
