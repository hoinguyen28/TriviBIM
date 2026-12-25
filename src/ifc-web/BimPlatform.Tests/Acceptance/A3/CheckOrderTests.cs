using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rule 7: the right comes before the content; the header and an unreadable body may come before the right.</summary>
[Collection(A3Collection.Name)]
public sealed class CheckOrderTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.7")]
    [MemberData(nameof(AccessMatrix.WithBody), MemberType = typeof(AccessMatrix))]
    public async Task A3_7_Wrong_content_is_422_only_for_callers_with_the_right(string method, string path)
    {
        var endpoint = AccessMatrix.Find(method, path);
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        var before = await ProjectSnapshot.TakeAsync(server, project.ProjectId);

        var wrong = new List<string>();
        foreach (var body in SampleBodies.For(endpoint, cast.Spare.Username).Wrong)
        foreach (var (who, name, caller) in cast.Everybody)
        {
            var expected = endpoint.Allows(who) ? 422 : endpoint.Expected(who);
            var response = await caller.SendAnyAsync(method, project.Fill(path), body);
            if ((int)response.Status != expected) wrong.Add($"{name}, expected {expected} for {body}: {response}");
        }

        wrong.Should().BeEmpty();
        await before.ExpectUnchangedAsync();
    }

    [Theory, Trait("Rule", "A3.3"), Trait("Rule", "A3.7")]
    [InlineData("PUT", AccessMatrix.Project + "/members/{userId}")]
    [InlineData("DELETE", AccessMatrix.Project + "/members/{userId}")]
    [InlineData("PUT", AccessMatrix.Project + "/models/{modelId}")]
    [InlineData("DELETE", AccessMatrix.Project + "/models/{modelId}")]
    [InlineData("POST", AccessMatrix.Project + "/models/{modelId}/versions")]
    [InlineData("DELETE", AccessMatrix.Project + "/models/{modelId}/versions/{versionId}")]
    public async Task A3_3_Member_without_the_right_gets_403_also_for_an_unknown_inner_id(string method, string path)
    {
        var endpoint = AccessMatrix.Find(method, path);
        var cast = await server.CastAsync();
        var ids = ProjectIds.Unknown() with { ProjectId = (await server.HouseAsync()).ProjectId };
        var body = SampleBodies.For(endpoint, cast.Spare.Username).Valid;

        foreach (var (who, name, caller) in cast.Everybody.Where(c => endpoint.Expected(c.Who) == 403 || endpoint.Allows(c.Who)))
            (await caller.SendAnyAsync(method, ids.Fill(path), body)).ExpectProblem(
                endpoint.Allows(who) ? HttpStatusCode.NotFound : HttpStatusCode.Forbidden, $"{name}, unknown id");
    }

    [Theory, Trait("Rule", "A3.7")]
    [MemberData(nameof(AccessMatrix.Changing), MemberType = typeof(AccessMatrix))]
    public async Task A3_7_Missing_header_is_403_for_every_session_and_401_without_sign_in(string method, string path)
    {
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        var unknown = ProjectIds.Unknown();
        var body = SampleBodies.For(AccessMatrix.Find(method, path), cast.Spare.Username).Valid;
        var before = await ProjectSnapshot.TakeAsync(server, project.ProjectId);

        foreach (var (who, name, caller) in cast.Everybody.Where(c => c.Caller.Csrf is not null))
        {
            caller.Csrf = null;
            try
            {
                var expected = who == Who.Nobody ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden;
                var forReal = await caller.SendAnyAsync(method, project.Fill(path), body);
                forReal.ExpectProblem(expected, $"{name}, no X-CSRF header");
                project.Mask(forReal).Should().Be(unknown.Mask(await caller.SendAnyAsync(method, unknown.Fill(path), body)), name);
            }
            finally
            {
                caller.Csrf = "1";
            }
        }

        await before.ExpectUnchangedAsync();
    }

    [Theory, Trait("Rule", "A3.4"), Trait("Rule", "A3.7")]
    [InlineData("PUT", AccessMatrix.Project)]
    [InlineData("POST", AccessMatrix.Project + "/members")]
    [InlineData("PUT", AccessMatrix.Project + "/members/{userId}")]
    [InlineData("POST", AccessMatrix.Project + "/models")]
    [InlineData("PUT", AccessMatrix.Project + "/models/{modelId}")]
    public async Task A3_7_Unreadable_body_changes_nothing_and_does_not_show_the_project(string method, string path)
    {
        var endpoint = AccessMatrix.Find(method, path);
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        var unknown = ProjectIds.Unknown();
        var before = await ProjectSnapshot.TakeAsync(server, project.ProjectId);

        foreach (var (who, name, caller) in cast.Everybody)
        {
            var response = await caller.SendAsync(method, project.Fill(path), "{ broken");
            // The contract lets the unreadable body be answered before the right, but does not demand it.
            ((int)response.Status).Should().BeOneOf(who == Who.Nobody ? [401] : [400, endpoint.Allows(who) ? 400 : endpoint.Expected(who)],
                "{0}: {1}", name, response);
            if (endpoint.Expected(who) == 404)
                project.Mask(response).Should().Be(unknown.Mask(await caller.SendAsync(method, unknown.Fill(path), "{ broken")), name);
        }

        await before.ExpectUnchangedAsync();
    }
}
