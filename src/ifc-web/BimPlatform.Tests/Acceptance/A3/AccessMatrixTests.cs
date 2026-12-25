using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Sends every request of <see cref="AccessMatrix"/> as every caller.</summary>
[Collection(A3Collection.Name)]
public sealed class AccessMatrixTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.2"), Trait("Rule", "A3.3"), Trait("Rule", "A3.4"), Trait("Rule", "A3.5"), Trait("Rule", "A3.19"), Trait("Rule", "A4.1")]
    [MemberData(nameof(AccessMatrix.All), MemberType = typeof(AccessMatrix))]
    public async Task A3_2_to_5_Every_caller_gets_the_answer_of_the_table(string method, string path)
    {
        var endpoint = AccessMatrix.Find(method, path);
        var cast = await server.CastAsync();
        var shared = endpoint.ChangesData ? await cast.CreateProjectAsync() : await server.HouseAsync();
        var body = SampleBodies.For(endpoint, cast.Spare.Username).Valid;
        var before = await ProjectSnapshot.TakeAsync(server, shared.ProjectId);

        var wrong = new List<string>();
        foreach (var (who, name, caller) in cast.Everybody.Where(c => !endpoint.ChangesData || !endpoint.Allows(c.Who)))
            Check(who, name, await caller.SendAnyAsync(method, shared.Fill(path), body));
        wrong.Should().BeEmpty();
        await before.ExpectUnchangedAsync();

        foreach (var (who, name, caller) in cast.Everybody.Where(c => endpoint.ChangesData && endpoint.Allows(c.Who)))
            Check(who, name, await caller.SendAnyAsync(method, (await cast.CreateProjectAsync()).Fill(path), body));
        wrong.Should().BeEmpty();

        void Check(Who who, string name, ApiResponse response)
        {
            var expected = endpoint.Expected(who);
            if ((int)response.Status != expected || (expected >= 400 && response.ContentType != "application/problem+json"))
                wrong.Add($"{name}, expected {expected}: {response}");
        }
    }

    [Theory, Trait("Rule", "A3.4"), Trait("Rule", "A3.5")]
    [MemberData(nameof(AccessMatrix.All), MemberType = typeof(AccessMatrix))]
    public async Task A3_4_Unknown_project_is_404_for_everybody_who_is_signed_in(string method, string path)
    {
        var cast = await server.CastAsync();
        var body = SampleBodies.For(AccessMatrix.Find(method, path), cast.Spare.Username).Valid;

        var wrong = new List<string>();
        foreach (var (who, name, caller) in cast.Everybody)
        {
            var response = await caller.SendAnyAsync(method, ProjectIds.Unknown().Fill(path), body);
            if (response.Status != (who == Who.Nobody ? HttpStatusCode.Unauthorized : HttpStatusCode.NotFound))
                wrong.Add($"{name}: {response}");
        }

        wrong.Should().BeEmpty();
    }

    [Theory, Trait("Rule", "A3.4")]
    [MemberData(nameof(AccessMatrix.All), MemberType = typeof(AccessMatrix))]
    public async Task A3_4_Outsiders_cannot_tell_a_project_from_an_unknown_id(string method, string path)
    {
        var endpoint = AccessMatrix.Find(method, path);
        var cast = await server.CastAsync();
        var real = endpoint.ChangesData ? await cast.CreateProjectAsync() : await server.HouseAsync();
        var unknown = ProjectIds.Unknown();
        var body = SampleBodies.For(endpoint, cast.Spare.Username).Valid;

        foreach (var (name, caller) in cast[Who.Outsider].Concat(cast[Who.AdminToken]))
        {
            var expected = await MaskedAsync(unknown);
            expected.Should().StartWith("404 application/problem+json", name);
            (await MaskedAsync(real)).Should().Be(expected, "{0}: real ids", name);
            (await MaskedAsync(unknown with { ProjectId = real.ProjectId })).Should().Be(expected, "{0}: other ids unknown", name);
            (await MaskedAsync(real with { ProjectId = unknown.ProjectId })).Should().Be(expected, "{0}: only the project unknown", name);

            async Task<string> MaskedAsync(ProjectIds ids) => ids.Mask(await caller.SendAnyAsync(method, ids.Fill(path), body));
        }
    }

    [Theory, Trait("Rule", "A3.4")]
    [InlineData("PATCH", "")]
    [InlineData("POST", "")]
    [InlineData("DELETE", "/members")]
    [InlineData("PATCH", "/members/{userId}")]
    [InlineData("PUT", "/models/{modelId}/versions/{versionId}")]
    [InlineData("POST", "/models/{modelId}/versions/{versionId}/download")]
    [InlineData("GET", "/ifc-files")]
    [InlineData("GET", "/nothing")]
    [InlineData("GET", "/members/not-a-guid")]
    [InlineData("DELETE", "/members/not-a-guid")]
    [InlineData("DELETE", "/models/not-a-guid")]
    [InlineData("DELETE", "/models/{modelId}/versions/not-a-guid")]
    [InlineData("GET", "/elements/not-a-guid")]
    [InlineData("GET", "/elements")]
    public async Task A3_4_Requests_that_no_endpoint_serves_do_not_show_the_project_either(string method, string tail)
    {
        var cast = await server.CastAsync();
        var real = await server.HouseAsync();
        var unknown = ProjectIds.Unknown();

        foreach (var (name, caller) in cast[Who.Outsider].Concat(cast[Who.AdminToken]))
        {
            var forReal = await caller.SendAsync(method, real.Fill(AccessMatrix.Project + tail));
            forReal.ExpectProblem(HttpStatusCode.NotFound, name);
            real.Mask(forReal).Should().Be(unknown.Mask(await caller.SendAsync(method, unknown.Fill(AccessMatrix.Project + tail))), name);
        }
    }
}
