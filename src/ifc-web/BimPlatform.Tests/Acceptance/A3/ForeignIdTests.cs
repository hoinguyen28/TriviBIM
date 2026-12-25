using System.Net;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Rule 18, and rule 14 for members: ids of one project in the address of another project of the same caller.</summary>
[Collection(A3Collection.Name)]
public sealed class ForeignIdTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.18"), Trait("Rule", "A3.14")]
    [MemberData(nameof(AccessMatrix.WithInnerId), MemberType = typeof(AccessMatrix))]
    public async Task A3_18_Id_of_another_project_is_like_an_unknown_id(string method, string path)
    {
        var endpoint = AccessMatrix.Find(method, path);
        var cast = await server.CastAsync();
        var other = endpoint.ChangesData ? await cast.CreateProjectAsync() : await server.HouseAsync();
        var own = await cast.CreateProjectAsync();
        // The target must be a member of the other project only.
        (await cast.ManagerSession.RemoveMemberAsync(own.ProjectId, cast.Target)).Expect(HttpStatusCode.NoContent, "setup");
        var foreign = other with { ProjectId = own.ProjectId };
        var unknown = ProjectIds.Unknown() with { ProjectId = own.ProjectId };
        var body = SampleBodies.For(endpoint, cast.Spare.Username).Valid;
        var before = await ProjectSnapshot.TakeAsync(server, own.ProjectId, other.ProjectId);

        foreach (var (_, name, caller) in cast.Everybody.Where(c => endpoint.Allows(c.Who)))
        {
            var response = await caller.SendAnyAsync(method, foreign.Fill(path), body);
            response.ExpectProblem(HttpStatusCode.NotFound, $"{name}: the id belongs to another project");
            foreign.Mask(response).Should().Be(unknown.Mask(await caller.SendAnyAsync(method, unknown.Fill(path), body)), name);
        }

        (await ProjectSnapshot.TakeAsync(server, own.ProjectId, other.ProjectId)).Should().Be(before);
    }

    [Fact, Trait("Rule", "A3.18")]
    public async Task A3_18_Model_and_element_of_the_other_project_stay_readable_there()
    {
        var cast = await server.CastAsync();
        var house = await server.HouseAsync();
        var own = await cast.CreateProjectAsync();
        var foreign = house with { ProjectId = own.ProjectId };

        foreach (var row in AccessMatrix.Rows.Where(r => r.Method == "GET" && (r.Tail.Contains("{fileId}") || r.Tail.Contains("{elementId}"))))
        {
            (await cast.ManagerSession.GetAsync(foreign.Fill(row.Path))).Expect(HttpStatusCode.NotFound, "the wrong project");
            (await cast.ManagerSession.GetAsync(house.Fill(row.Path))).Expect(HttpStatusCode.OK, "the right project");
        }
    }

    [Fact, Trait("Rule", "A3.18")]
    public async Task A3_18_File_list_and_count_have_only_the_files_of_the_project()
    {
        var (_, manager) = await server.NewUserAsync();
        using var _1 = manager;
        var first = await manager.CreateProjectAsync();
        var second = await manager.CreateProjectAsync();
        var fileId = await manager.UploadSmallFileAsync(first);

        (await manager.GetAsync(ProjectCalls.PathOf(first, "/ifc-files"))).Json.EnumerateArray()
            .Select(f => f.GetProperty("id").GetGuid()).Should().Equal(fileId);
        (await manager.GetAsync(ProjectCalls.PathOf(second, "/ifc-files"))).Expect(HttpStatusCode.OK, "no files")
            .Json.GetArrayLength().Should().Be(0);
        (await manager.ReadProjectAsync(second)).GetProperty("ifcFileCount").GetInt32().Should().Be(0);
    }
}
