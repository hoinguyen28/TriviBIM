using System.Net;
using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>The addresses of A3.16 that A4 replaces.</summary>
[Collection(A4Collection.Name)]
public sealed class RemovedAddressTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A4.Addresses")]
    [InlineData("GET", "/ifc-files")]
    [InlineData("POST", "/ifc-files")]
    [InlineData("GET", "/ifc-files/{versionId}")]
    [InlineData("DELETE", "/ifc-files/{versionId}")]
    [InlineData("GET", "/ifc-files/{versionId}/download")]
    [InlineData("GET", "/ifc-files/{versionId}/model")]
    [InlineData("GET", "/ifc-files/{versionId}/model/elements")]
    public async Task A4_Addresses_below_ifc_files_are_404(string method, string tail)
    {
        var cast = await server.CastAsync();
        var project = await server.HouseAsync();

        foreach (var caller in new[] { cast.ManagerSession, cast.AdminSession })
            (await caller.SendAnyAsync(method, project.Fill(AccessMatrix.Project + tail), method == "POST" ? UploadBody.Small : null))
                .ExpectProblem(HttpStatusCode.NotFound, "the address was removed");
    }
}
