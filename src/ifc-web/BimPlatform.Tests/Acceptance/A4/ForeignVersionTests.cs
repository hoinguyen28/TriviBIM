using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>Rule 2 inside one project. Ids of another project are in <see cref="ForeignIdTests"/>.</summary>
[Collection(A4Collection.Name)]
public sealed class ForeignVersionTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A4.2")]
    public async Task A4_2_Version_of_another_model_is_like_an_unknown_id()
    {
        var owner = await server.NewModelAsync();
        var versionId = await owner.UploadAndReadAsync(UploadBody.House);
        var other = await ModelClient.CreateAsync(owner.Caller, owner.ProjectId);
        await other.UploadAndReadAsync(UploadBody.Small);
        var foreign = ProjectIds.Unknown() with { ProjectId = owner.ProjectId, ModelId = other.Id, VersionId = versionId };
        var unknown = foreign with { VersionId = Guid.NewGuid() };
        var before = await ProjectSnapshot.TakeAsync(server, owner.ProjectId);

        var rows = AccessMatrix.Rows.Where(r => r.Tail.Contains("{versionId}")).ToList();
        rows.Should().NotBeEmpty();
        foreach (var row in rows)
        {
            var response = await owner.Caller.SendAsync(row.Method, foreign.Fill(row.Path));
            response.ExpectProblem(HttpStatusCode.NotFound, "the version belongs to another model");
            foreign.Mask(response).Should().Be(unknown.Mask(await owner.Caller.SendAsync(row.Method, unknown.Fill(row.Path))));
        }

        await before.ExpectUnchangedAsync();
    }
}
