using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3.Probe;

/// <summary>Rule 19 for an endpoint that is added later.</summary>
[Collection(A3Collection.Name)]
public sealed class FailClosedTests(ProjectServer server)
{
    private static readonly (string Method, string Path)[] Requests =
    [
        ("GET", AccessMatrix.Project + "/undeclared"),
        ("POST", AccessMatrix.Project + "/undeclared"),
        ("PUT", AccessMatrix.Project + "/undeclared/{versionId}"),
        ("DELETE", AccessMatrix.Project + "/undeclared/{versionId}"),
        ("GET", AccessMatrix.Project + "/undeclared-other-name"),
        ("GET", AccessMatrix.Project + "/undeclared-text"),
    ];

    [Fact, Trait("Rule", "A3.19")]
    public async Task A3_19_Endpoint_that_does_not_say_which_right_it_needs_never_succeeds()
    {
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        await using var probe = new UndeclaredServer(server.App);
        ServerEndpoints.List(probe.Services).Should()
            .Contain(Requests.Select(r => ServerEndpoints.Normalize(r.Method, r.Path)), "otherwise a 404 would prove nothing");

        var wrong = new List<string>();
        foreach (var (_, name, original) in cast.Everybody)
        {
            using var caller = probe.Copy(original);
            foreach (var (method, path) in Requests)
            {
                var response = await caller.SendAsync(method, project.Fill(path));
                if ((int)response.Status < 400) wrong.Add($"{name}: {response}");
            }
        }

        wrong.Should().BeEmpty();
        UndeclaredController.Runs.Should().Be(0, "a refused request must not run the endpoint");
        using var manager = probe.Copy(cast.ManagerSession);
        (await manager.GetAsync(project.Fill(AccessMatrix.Project))).Expect(HttpStatusCode.OK, "the declared endpoints still work");
    }
}
