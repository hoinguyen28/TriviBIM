using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>
/// The migration leaves projects of former settings-file users without any member; only administrators see them.
/// </summary>
[Collection(A3Collection.Name)]
public sealed class ReviewManagerlessProjectTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.14"), Trait("Rule", "A3.15")]
    [InlineData("remove")]
    [InlineData("change")]
    public async Task A3_15_Member_who_is_no_manager_can_be_changed_and_removed_in_a_project_without_manager(string action)
    {
        var admin = (await server.CastAsync()).AdminSession;
        var viewer = await server.Accounts.CreateAccountAsync();
        var projectId = await admin.CreateProjectAsync("Migrated");
        await new Database(server.App.ConnectionString).QueryAsync($"""DELETE FROM "ProjectMembers" WHERE "ProjectId" = '{projectId}'""");
        await admin.AddMemberAsync(projectId, viewer, "viewer");

        if (action == "remove")
            (await admin.RemoveMemberAsync(projectId, viewer)).Expect(HttpStatusCode.NoContent, "a viewer is not the last manager");
        else
            (await admin.SetRoleAsync(projectId, viewer, "engineer")).Expect(HttpStatusCode.OK, "a viewer is not the last manager");
    }
}
