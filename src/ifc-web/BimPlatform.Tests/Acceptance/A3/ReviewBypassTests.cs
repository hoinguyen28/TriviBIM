using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Unusual methods, spellings and sign-ins that could go around the project check.</summary>
[Collection(A3Collection.Name)]
public sealed class ReviewBypassTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A3.4")]
    public async Task A3_4_Unusual_requests_do_not_show_an_outsider_that_the_project_exists()
    {
        var cast = await server.CastAsync();
        var real = await server.HouseAsync();
        var unknown = ProjectIds.Unknown();
        var wrong = new List<string>();
        foreach (var (_, name, caller) in cast.Everybody.Where(c => c.Who is Who.Outsider or Who.AdminToken))
        foreach (var method in new[] { "GET", "HEAD", "OPTIONS", "PATCH", "POST", "PUT", "DELETE", "TRACE" })
        foreach (var path in Spellings())
        {
            var response = await SendAsync(real);
            if ((int)response.Status < 400 || real.Mask(response) != unknown.Mask(await SendAsync(unknown)))
                wrong.Add($"{name}: {response}");

            Task<ApiResponse> SendAsync(ProjectIds ids) => caller.SendAsync(method, path(ids), null,
                ("X-HTTP-Method-Override", "GET"), ("Origin", "https://other.example"));
        }

        wrong.Should().BeEmpty();
    }

    [Fact, Trait("Rule", "A3.5"), Trait("Rule", "A3.6")]
    public async Task A3_5_Token_decides_when_an_administrator_cookie_comes_with_it()
    {
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        var cookie = cast.AdminSession.Cookie;
        using var outsider = server.Accounts.WithToken((await server.Accounts.IssueTokenAsync(await server.Accounts.CreateAccountAsync())).Token, cookie);
        using var viewer = server.Accounts.WithToken((await server.Accounts.IssueTokenAsync(cast.Viewer)).Token, cookie);

        (await outsider.GetAsync(ProjectCalls.PathOf(project.ProjectId))).Expect(HttpStatusCode.NotFound, "no member");
        (await outsider.ListProjectsAsync()).Should().BeEmpty();
        (await viewer.DeleteAsync(ProjectCalls.PathOf(project.ProjectId))).Expect(HttpStatusCode.Forbidden, "a viewer");
    }

    private static IEnumerable<Func<ProjectIds, string>> Spellings()
    {
        foreach (var tail in new[] { "", "/", "/members", "/MEMBERS/", "/models", "/models/{modelId}", "/models/{modelId}/versions/{versionId}/download",
                     "/models/{modelId}/versions/{versionId}/content", "/elements/{elementId}", "/elements", "/members/not-an-id", "//members", "?projectId={versionId}" })
            yield return ids => ids.Fill(AccessMatrix.Project + tail);
        foreach (var format in new[] { "N", "B", "P", "X" })
            yield return ids => $"/api/v1/projects/{Uri.EscapeDataString(ids.ProjectId.ToString(format))}";
        yield return ids => $"/API/V1/Projects/{ids.ProjectId.ToString().ToUpperInvariant()}";
        yield return ids => $"/api/v1/projects/%20{ids.ProjectId}%20";
        yield return ids => $"/api/v1/projects%2F{ids.ProjectId}";
        yield return ids => $"/api/v1/projects/x/..%2F{ids.ProjectId}";
        yield return ids => $"/api/v1/ifc-files/{ids.VersionId}/model";
    }
}
