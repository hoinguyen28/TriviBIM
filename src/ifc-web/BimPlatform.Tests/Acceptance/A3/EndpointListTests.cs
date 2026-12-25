using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Compares the running server with the access matrix and the removed addresses.</summary>
[Collection(A3Collection.Name)]
public sealed class EndpointListTests(ProjectServer server)
{
    private static readonly List<string> Listed =
        AccessMatrix.Rows.Select(r => ServerEndpoints.Normalize(r.Method, r.Path)).Order(StringComparer.Ordinal).ToList();

    [Fact, Trait("Rule", "A3.19")]
    public void A3_19_Every_project_endpoint_of_the_server_is_in_the_access_matrix()
    {
        var served = ServerEndpoints.List(server.App.Services).Where(e => e.Contains(" /api/v1/projects/", StringComparison.Ordinal)).ToList();

        served.Should().NotBeEmpty();
        served.Except(Listed).Should().BeEmpty("a new endpoint needs a row in AccessMatrix.Rows");
    }

    [Fact, Trait("Rule", "A3.16")]
    public void A3_16_The_server_has_every_endpoint_of_the_access_matrix() =>
        Listed.Except(ServerEndpoints.List(server.App.Services)).Should().BeEmpty();

    [Fact, Trait("Rule", "A3.17")]
    public void A3_17_The_server_has_no_endpoint_at_the_old_addresses() =>
        ServerEndpoints.List(server.App.Services).Where(e => e.Contains(" /api/v1/ifc-files") || e.Contains(" /api/v1/elements"))
            .Should().BeEmpty();
}
