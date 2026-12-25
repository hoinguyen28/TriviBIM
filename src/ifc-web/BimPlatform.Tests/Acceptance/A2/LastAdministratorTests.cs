using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

/// <summary>Every test starts and ends with the root account as the only enabled administrator.</summary>
public sealed class LastAdministratorTests(AccountServer server) : IClassFixture<AccountServer>
{
    [Theory, Trait("Rule", "A2.29")]
    [InlineData(false, false)]
    [InlineData(true, true)]
    [InlineData(false, true)]
    public async Task A2_29_Last_administrator_cannot_be_removed(bool isAdmin, bool isDisabled)
    {
        using var root = await server.SignInAsRootAsync();
        // Neither a normal user nor a disabled administrator counts.
        await AccountServer.CreateAccountAsync(root);
        var disabled = await AccountServer.CreateAccountAsync(root, isAdmin: true);
        (await AccountServer.UpdateAsync(root, disabled, true, isDisabled: true)).Expect(HttpStatusCode.OK, "disable the second administrator");
        var before = (await root.GetAsync("/api/v1/users")).Body;

        var response = await root.PutAsync($"/api/v1/users/{server.Root.UserId}",
            new { displayName = "Must not be stored", isAdmin, isDisabled });

        response.ExpectProblem(HttpStatusCode.Conflict, "remove the last administrator");
        var after = await root.GetAsync("/api/v1/users");
        after.Expect(HttpStatusCode.OK, "the session of the last administrator still works");
        after.Body.Should().Be(before);
    }

    [Fact, Trait("Rule", "A2.29")]
    public async Task A2_29_Administrator_can_go_while_another_one_stays()
    {
        using var root = await server.SignInAsRootAsync();
        var second = await AccountServer.CreateAccountAsync(root, isAdmin: true);
        using var session = await server.SignInAsync(second);

        (await AccountServer.UpdateAsync(session, second, false, false)).Expect(HttpStatusCode.OK, "remove the own right");
        (await AccountServer.UpdateAsync(root, server.Root, true, false)).Expect(HttpStatusCode.OK, "a harmless update of the last one");
        (await AccountServer.UpdateAsync(root, server.Root, false, false)).Expect(HttpStatusCode.Conflict, "root is the last one now");
    }

    [Theory, Trait("Rule", "A2.29")]
    [InlineData("each other", false)]
    [InlineData("themselves", false)]
    [InlineData("each other", true)]
    [InlineData("themselves", true)]
    public async Task A2_29_Two_administrators_removed_at_the_same_moment_leave_one(string target, bool holdWrites)
    {
        var rounds = holdWrites ? 2 : 6;
        for (var round = 0; round < rounds; round++)
        {
            using var root = await server.SignInAsRootAsync();
            var second = await AccountServer.CreateAccountAsync(root, isAdmin: true);
            using var other = await server.SignInAsync(second);
            var (rootTarget, otherTarget) = target == "each other" ? (second, server.Root) : (server.Root, second);
            var disable = round % 2 == 0;

            Func<Task<ApiResponse>>[] removals =
            [
                () => AccountServer.UpdateAsync(root, rootTarget, isAdmin: disable, isDisabled: disable),
                () => AccountServer.UpdateAsync(other, otherTarget, isAdmin: disable, isDisabled: disable),
            ];
            var responses = holdWrites
                ? await HeldWrites.RunAsync(server.App, second.Username, removals)
                : await Task.WhenAll(removals.Select(r => r()));

            responses.Count(r => r.Status == HttpStatusCode.OK).Should().Be(1, "round {0}: {1} | {2}", round, responses[0], responses[1]);
            responses.Single(r => r.Status != HttpStatusCode.OK).Status.Should().BeOneOf(
                HttpStatusCode.Conflict, HttpStatusCode.Forbidden, HttpStatusCode.Unauthorized);

            var rootRemains = (responses[0].Status == HttpStatusCode.OK) == (rootTarget == second);
            var (survivor, remaining) = rootRemains ? (server.Root, second) : (second, server.Root);
            using var admin = await server.SignInAsync(survivor);
            (await AccountServer.ListUsersAsync(admin))
                .Count(u => u.GetProperty("isAdmin").GetBoolean() && !u.GetProperty("isDisabled").GetBoolean()).Should().Be(1);
            if (remaining == server.Root)
            {
                (await AccountServer.UpdateAsync(admin, server.Root, true, false)).Expect(HttpStatusCode.OK, "restore root");
                (await AccountServer.UpdateAsync(admin, second, false, false)).Expect(HttpStatusCode.OK, "step down");
            }
        }
    }
}
