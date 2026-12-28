using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rules 13 and 15 for requests at the same moment, free and with <see cref="HeldWrites"/>.</summary>
[Collection(A3Collection.Name)]
public sealed class MemberRaceTests(ProjectServer server)
{
    private static int Rounds(bool holdWrites) => holdWrites ? 2 : 5;

    [Theory, Trait("Rule", "A3.13")]
    [InlineData(false, false)]
    [InlineData(false, true)]
    [InlineData(true, false)]
    [InlineData(true, true)]
    public async Task A3_13_Requests_for_one_account_at_once_create_one_member(bool differentRoles, bool holdWrites)
    {
        var (owner, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var member = await server.Accounts.CreateAccountAsync();
        string[] roles = differentRoles ? ["viewer", "engineer", "checker", "manager"] : ["viewer", "viewer", "viewer", "viewer"];
        for (var round = 0; round < Rounds(holdWrites); round++)
        {
            var projectId = await server.CreateProjectAsync(manager);

            var responses = await RunAsync(holdWrites, owner,
                roles.Select(role => (Func<Task<ApiResponse>>)(() => manager.TryAddMemberAsync(projectId, member.Username, role))).ToArray());

            var created = responses.Where(r => r.Status == HttpStatusCode.Created).ToList();
            created.Should().HaveCount(1, "{0}", string.Join(" | ", responses.Select(r => r.ToString())));
            responses.Except(created).Should().OnlyContain(r => r.Status == HttpStatusCode.Conflict);
            (await manager.ListRolesAsync(projectId)).Should()
                .BeEquivalentTo(owner.Username + " manager", $"{member.Username} {created[0].Json.GetProperty("role").GetString()}");
        }
    }

    [Theory, Trait("Rule", "A3.15")]
    [InlineData("each other", false)]
    [InlineData("each other", true)]
    [InlineData("themselves", false)]
    [InlineData("themselves", true)]
    public async Task A3_15_Two_managers_who_go_at_the_same_moment_leave_one(string target, bool holdWrites)
    {
        var (first, firstSession) = await server.NewUserAsync();
        var (second, secondSession) = await server.NewUserAsync();
        using var _1 = firstSession;
        using var _2 = secondSession;
        using var root = await server.Accounts.SignInAsRootAsync();
        var (byFirst, bySecond) = target == "each other" ? (second, first) : (first, second);
        for (var round = 0; round < Rounds(holdWrites); round++)
        {
            var projectId = await server.CreateProjectAsync(firstSession);
            await firstSession.AddMemberAsync(projectId, second, "manager");

            // Both remove, both change, or one of each.
            var kind = round % 3;
            var responses = await RunAsync(holdWrites, first,
                () => GoAsync(firstSession, projectId, byFirst, remove: kind != 1),
                () => GoAsync(secondSession, projectId, bySecond, remove: kind == 0));

            responses.Count(r => (int)r.Status < 300).Should().Be(1, "round {0}: {1} | {2}", round, responses[0], responses[1]);
            responses.Single(r => (int)r.Status >= 300).Status.Should()
                .BeOneOf(HttpStatusCode.Conflict, HttpStatusCode.Forbidden, HttpStatusCode.NotFound);
            (await root.ListRolesAsync(projectId)).Count(m => m.EndsWith(" manager")).Should().Be(1);
        }
    }

    private static Task<ApiResponse> GoAsync(ApiCaller caller, Guid projectId, Account member, bool remove) =>
        remove ? caller.RemoveMemberAsync(projectId, member) : caller.SetRoleAsync(projectId, member, "viewer");

    // The id of a member finds the table of the members, whatever it is called.
    private Task<ApiResponse[]> RunAsync(bool holdWrites, Account member, params Func<Task<ApiResponse>>[] requests) => holdWrites
        ? HeldWrites.RunAsync(server.App, member.UserId.ToString(), requests)
        : Task.WhenAll(requests.Select(r => r()));
}
