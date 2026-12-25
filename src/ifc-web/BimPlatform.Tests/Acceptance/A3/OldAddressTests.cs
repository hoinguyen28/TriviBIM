using System.Net;

namespace BimPlatform.Tests.Acceptance.A3;

[Collection(A3Collection.Name)]
public sealed class OldAddressTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.17")]
    [InlineData("GET", "/api/v1/ifc-files/{versionId}")]
    [InlineData("DELETE", "/api/v1/ifc-files/{versionId}")]
    [InlineData("GET", "/api/v1/ifc-files/{versionId}/download")]
    [InlineData("GET", "/api/v1/ifc-files/{versionId}/model")]
    [InlineData("GET", "/api/v1/ifc-files/{versionId}/model/elements")]
    [InlineData("GET", "/api/v1/elements/{elementId}")]
    public async Task A3_17_Old_address_with_a_real_id_is_404(string method, string path)
    {
        var cast = await server.CastAsync();
        // A server that still deletes at the old address must not take the shared model away.
        var ids = method == "GET" ? await server.HouseAsync() : await cast.CreateProjectAsync();
        using var anonymous = server.Accounts.Anonymous();

        foreach (var caller in new[] { cast.ManagerSession, cast.AdminSession, anonymous })
            (await caller.SendAsync(method, ids.Fill(path))).ExpectProblem(HttpStatusCode.NotFound, "the address was removed");
    }
}
