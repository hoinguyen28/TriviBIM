using System.Net;

namespace BimPlatform.Tests.Acceptance.A2;

/// <summary>/health during a database outage, asked by a client that also sends a sign-in, as every browser with a session does.</summary>
public sealed class ReviewHealthTests
{
    [Theory, Trait("Rule", "A2.23"), Trait("Rule", "A1.7")]
    [InlineData("nothing")]
    [InlineData("token")]
    [InlineData("bad token")]
    [InlineData("cookie")]
    public async Task A1_7_Health_is_503_during_an_outage_whatever_sign_in_is_sent(string sent)
    {
        var server = new AccountServer();
        await server.InitializeAsync();
        try
        {
            using var session = await server.SignInAsRootAsync();
            var token = await server.IssueTokenAsync(server.Root);
            using var caller = sent switch
            {
                "token" => server.WithToken(token.Token),
                "bad token" => server.WithToken("not-a-token"),
                "cookie" => server.WithCookie(session.Cookie),
                _ => server.Anonymous(),
            };
            (await caller.GetAsync("/health")).Expect(HttpStatusCode.OK, "before the outage");

            await new Database(server.App.ConnectionString).BlockConnectionsAsync();

            for (var i = 0; i < 2; i++)
            {
                var health = await caller.GetAsync("/health");
                health.Expect(HttpStatusCode.ServiceUnavailable, "the database does not answer");
                Assert.Equal("""{"status":"Unhealthy"}""", health.Body);
            }
        }
        finally
        {
            await server.DisposeAsync();
        }
    }
}
