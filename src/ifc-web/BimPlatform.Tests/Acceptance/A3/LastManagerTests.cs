using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rule 15 without races.</summary>
[Collection(A3Collection.Name)]
public sealed class LastManagerTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.15")]
    [InlineData("the manager with a session")]
    [InlineData("the manager with a token")]
    [InlineData("an administrator")]
    public async Task A3_15_Last_manager_cannot_be_changed_or_removed(string by)
    {
        var (owner, session) = await server.NewUserAsync();
        using var _1 = session;
        using var caller = by switch
        {
            "an administrator" => await server.Accounts.SignInAsRootAsync(),
            "the manager with a token" => await server.TokenOfAsync(owner),
            _ => await server.Accounts.SignInAsync(owner),
        };
        var projectId = await server.CreateProjectAsync(session);
        // Members with other roles and managers of other projects do not count.
        await session.AddMemberAsync(projectId, await server.Accounts.CreateAccountAsync(), "engineer");
        await server.CreateProjectAsync(session);
        var before = await session.ListRolesAsync(projectId);

        foreach (var role in new[] { "checker", "engineer", "viewer" })
            (await caller.SetRoleAsync(projectId, owner, role)).ExpectProblem(HttpStatusCode.Conflict, "last manager to " + role);
        (await caller.RemoveMemberAsync(projectId, owner)).ExpectProblem(HttpStatusCode.Conflict, "remove the last manager");
        (await caller.SetRoleAsync(projectId, owner, "manager")).Expect(HttpStatusCode.OK, "no change");

        (await session.ListRolesAsync(projectId)).Should().Equal(before);
    }

    [Fact, Trait("Rule", "A3.15")]
    public async Task A3_15_Manager_can_leave_while_another_one_stays()
    {
        var (_, first) = await server.NewUserAsync();
        var (second, session) = await server.NewUserAsync();
        using var _1 = first;
        using var _2 = session;
        var projectId = await server.CreateProjectAsync(first);
        await first.AddMemberAsync(projectId, second, "manager");

        (await session.RemoveMemberAsync(projectId, second)).Expect(HttpStatusCode.NoContent, "leave");

        (await session.GetAsync(ProjectCalls.PathOf(projectId))).ExpectProblem(HttpStatusCode.NotFound, "no member any more");
        (await first.ListMembersAsync(projectId)).Should().HaveCount(1);
    }

    [Fact, Trait("Rule", "A3.15")]
    public async Task A3_15_Disabled_manager_counts()
    {
        var (owner, manager) = await server.NewUserAsync();
        using var _1 = manager;
        using var root = await server.Accounts.SignInAsRootAsync();
        var disabled = await AccountServer.CreateAccountAsync(root);
        var projectId = await server.CreateProjectAsync(manager);
        await manager.AddMemberAsync(projectId, disabled, "manager");
        (await AccountServer.UpdateAsync(root, disabled, false, isDisabled: true)).Expect(HttpStatusCode.OK, "disable");

        (await manager.SetRoleAsync(projectId, owner, "viewer")).Expect(HttpStatusCode.OK, "the disabled manager stays");
        (await root.RemoveMemberAsync(projectId, disabled)).ExpectProblem(HttpStatusCode.Conflict, "the disabled one is the last");
        (await root.SetRoleAsync(projectId, disabled, "viewer")).ExpectProblem(HttpStatusCode.Conflict, "the disabled one is the last");

        (await root.ListRolesAsync(projectId)).Should().BeEquivalentTo(owner.Username + " viewer", disabled.Username + " manager");
    }
}
