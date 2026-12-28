using System.Net;
using System.Text.Json;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Listing, adding, changing and removing members.</summary>
[Collection(A3Collection.Name)]
public sealed class MemberTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A3.12")]
    public async Task A3_12_List_is_ordered_without_regard_to_case_and_has_only_the_agreed_fields()
    {
        var (owner, manager) = await server.NewUserAsync();
        using var _1 = manager;
        using var root = await server.Accounts.SignInAsRootAsync();
        var projectId = await server.CreateProjectAsync(manager);
        // Starts after "user.", the prefix of the manager's name.
        var prefix = AccountServer.NewName("zz") + ".";
        foreach (var end in new[] { "D", "b", "a", "C", "e" })
            await manager.AddMemberAsync(projectId, await AccountServer.CreateAccountAsync(root, username: prefix + end), "viewer");

        var members = await manager.ListMembersAsync(projectId);

        members.Select(m => m.GetProperty("username").GetString()).Should()
            .Equal(owner.Username, prefix + "a", prefix + "b", prefix + "C", prefix + "D", prefix + "e");
        ExpectItem(members[0], owner, "manager");
    }

    [Theory, Trait("Rule", "A3.1"), Trait("Rule", "A3.13"), Trait("Rule", "A3.14")]
    [InlineData("manager")]
    [InlineData("checker")]
    [InlineData("engineer")]
    [InlineData("viewer")]
    public async Task A3_13_and_14_Every_role_can_be_given_when_adding_and_when_changing(string role)
    {
        var cast = await server.CastAsync();
        var (manager, added, changed) = (cast.ManagerSession, cast.Spare, cast.Target);
        var projectId = await server.CreateProjectAsync(manager);
        await manager.AddMemberAsync(projectId, changed, role == "viewer" ? "engineer" : "viewer");

        var add = await manager.TryAddMemberAsync(projectId, added.Username.ToUpperInvariant(), role);
        var change = await manager.SetRoleAsync(projectId, changed, role);
        var again = await manager.SetRoleAsync(projectId, changed, role);

        ExpectItem(add.Expect(HttpStatusCode.Created, "add").Json, added, role);
        ExpectItem(change.Expect(HttpStatusCode.OK, "change").Json, changed, role);
        ExpectItem(again.Expect(HttpStatusCode.OK, "the same role again").Json, changed, role);
        (await manager.ListRolesAsync(projectId)).Should().Contain([$"{added.Username} {role}", $"{changed.Username} {role}"]);
    }

    [Theory, Trait("Rule", "A3.1")]
    [InlineData("\"owner\"", 422)]
    [InlineData("\"Viewer\"", 422)]
    [InlineData("\"VIEWER\"", 422)]
    [InlineData("\" viewer\"", 422)]
    [InlineData("\"\"", 422)]
    [InlineData("\"0\"", 422)]
    [InlineData("\"1\"", 422)]
    [InlineData("\"viewer,engineer\"", 422)]
    [InlineData("\"viewer\\u0000\"", 422)]
    [InlineData("null", 422)]
    [InlineData("1", 422, 400)]
    [InlineData("[\"viewer\"]", 422, 400)]
    public async Task A3_1_Any_other_role_is_refused(string roleJson, params int[] allowed)
    {
        var cast = await server.CastAsync();
        var (manager, member, other) = (cast.ManagerSession, cast.Target, cast.Spare);
        var projectId = await server.CreateProjectAsync(manager);
        await manager.AddMemberAsync(projectId, member, "checker");
        var before = await manager.ListRolesAsync(projectId);

        foreach (var response in new[]
                 {
                     await manager.PostAsync(ProjectCalls.PathOf(projectId, "/members"), $$"""{"username":"{{other.Username}}","role":{{roleJson}}}"""),
                     await manager.PutAsync(ProjectCalls.PathOf(projectId, $"/members/{member.UserId}"), $$"""{"role":{{roleJson}}}"""),
                 })
        {
            ((int)response.Status).Should().BeOneOf(allowed, "{0}", response);
            if ((int)response.Status == 422) response.ExpectFieldError("role", "the role is wrong");
        }

        (await manager.ListRolesAsync(projectId)).Should().Equal(before);
    }

    [Fact, Trait("Rule", "A3.1")]
    public async Task A3_1_Role_is_required()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var member = await server.Accounts.CreateAccountAsync();
        var projectId = await server.CreateProjectAsync(manager);

        (await manager.PostAsync(ProjectCalls.PathOf(projectId, "/members"), new { username = member.Username })).ExpectFieldError("role", "add");
        await manager.AddMemberAsync(projectId, member, "viewer");
        (await manager.PutAsync(ProjectCalls.PathOf(projectId, $"/members/{member.UserId}"), new { })).ExpectFieldError("role", "change");
    }

    [Fact, Trait("Rule", "A3.13")]
    public async Task A3_13_Unknown_disabled_or_missing_account_is_a_field_error()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        using var root = await server.Accounts.SignInAsRootAsync();
        var disabled = await AccountServer.CreateAccountAsync(root);
        (await AccountServer.UpdateAsync(root, disabled, false, isDisabled: true)).Expect(HttpStatusCode.OK, "disable");
        var projectId = await server.CreateProjectAsync(manager);
        var before = await manager.ListRolesAsync(projectId);

        foreach (var username in new[] { AccountServer.NewName("nobody"), disabled.Username, "", "  ", "nul\0name", null })
            (await manager.PostAsync(ProjectCalls.PathOf(projectId, "/members"), new { username, role = "viewer" }))
                .ExpectFieldError("username", $"user name '{username}'");
        (await manager.PostAsync(ProjectCalls.PathOf(projectId, "/members"), new { role = "viewer" })).ExpectFieldError("username", "no name");

        (await manager.ListRolesAsync(projectId)).Should().Equal(before);
    }

    [Fact, Trait("Rule", "A3.13")]
    public async Task A3_13_Existing_member_is_409_and_keeps_the_role()
    {
        var (owner, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var member = await server.Accounts.CreateAccountAsync();
        var projectId = await server.CreateProjectAsync(manager);
        await manager.AddMemberAsync(projectId, member, "engineer");
        var before = await manager.ListRolesAsync(projectId);

        foreach (var username in new[] { member.Username, member.Username.ToUpperInvariant(), owner.Username })
            (await manager.TryAddMemberAsync(projectId, username, "viewer")).ExpectProblem(HttpStatusCode.Conflict, "already a member");

        (await manager.ListRolesAsync(projectId)).Should().Equal(before);
    }

    [Fact, Trait("Rule", "A3.14")]
    public async Task A3_14_No_member_with_this_id_is_404()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var outsider = await server.Accounts.CreateAccountAsync();
        var projectId = await server.CreateProjectAsync(manager);
        var before = await manager.ListRolesAsync(projectId);

        foreach (var member in new[] { outsider, outsider with { UserId = Guid.NewGuid() } })
        {
            (await manager.SetRoleAsync(projectId, member, "viewer")).ExpectProblem(HttpStatusCode.NotFound, "change");
            (await manager.RemoveMemberAsync(projectId, member)).ExpectProblem(HttpStatusCode.NotFound, "remove");
        }

        (await manager.ListRolesAsync(projectId)).Should().Equal(before);
    }

    [Fact, Trait("Rule", "A3.14")]
    public async Task A3_14_Removed_member_can_be_added_again_and_other_projects_are_not_affected()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var member = await server.Accounts.CreateAccountAsync();
        var projectId = await server.CreateProjectAsync(manager);
        var other = await server.CreateProjectAsync(manager);
        await manager.AddMemberAsync(projectId, member, "engineer");
        await manager.AddMemberAsync(other, member, "checker");

        (await manager.RemoveMemberAsync(projectId, member)).Expect(HttpStatusCode.NoContent, "remove").Body.Should().BeEmpty();
        (await manager.RemoveMemberAsync(projectId, member)).ExpectProblem(HttpStatusCode.NotFound, "remove again");
        (await manager.ListMembersAsync(projectId)).Should().HaveCount(1);
        (await manager.ListRolesAsync(other)).Should().Contain(member.Username + " checker");
        await manager.AddMemberAsync(projectId, member, "viewer");

        (await manager.ListRolesAsync(projectId)).Should().Contain(member.Username + " viewer");
    }

    private static void ExpectItem(JsonElement item, Account account, string role)
    {
        item.EnumerateObject().Select(p => p.Name).Should().BeEquivalentTo("userId", "username", "displayName", "role");
        item.GetProperty("userId").GetGuid().Should().Be(account.UserId);
        item.GetProperty("username").GetString().Should().Be(account.Username);
        item.GetProperty("displayName").GetString().Should().Be(account.DisplayName);
        item.GetProperty("role").GetString().Should().Be(role);
    }
}
