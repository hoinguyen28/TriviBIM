using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A2;

public sealed class RemovedSettingsTests(RemovedSettingsTests.OldSettingsServer server)
    : IClassFixture<RemovedSettingsTests.OldSettingsServer>
{
    private const string JwtKey = "an-old-signing-key-that-is-long-enough-for-hmac-sha256-0123456789";
    private const string OldPassword = "old settings password";

    [Theory, Trait("Rule", "A2.31")]
    [InlineData("old.user")]
    [InlineData(AccountServer.RootName)]
    public async Task A2_31_Users_from_the_settings_cannot_sign_in(string username)
    {
        (await server.TryLoginAsync(username, OldPassword)).Expect(HttpStatusCode.Unauthorized, "login with the old settings");
        (await server.TryTokenAsync(username, OldPassword)).Expect(HttpStatusCode.Unauthorized, "token with the old settings");
    }

    [Fact, Trait("Rule", "A2.31"), Trait("Rule", "A2.23")]
    public async Task A2_31_Jwt_signed_with_the_old_key_is_refused()
    {
        var now = DateTimeOffset.UtcNow;
        var claims = new Dictionary<string, object>
        {
            ["sub"] = server.Root.UserId.ToString(),
            ["nameid"] = server.Root.UserId.ToString(),
            ["unique_name"] = server.Root.Username,
            ["name"] = server.Root.Username,
            ["role"] = "Admin",
            ["iss"] = "old-issuer",
            ["aud"] = "old-audience",
            ["nbf"] = now.AddMinutes(-5).ToUnixTimeSeconds(),
            ["iat"] = now.AddMinutes(-5).ToUnixTimeSeconds(),
            ["exp"] = now.AddHours(1).ToUnixTimeSeconds(),
        };
        foreach (var algorithm in new[] { "HS256", "none" })
        {
            var content = Part(new { alg = algorithm, typ = "JWT" }) + "." + Part(claims);
            var signature = algorithm == "none" ? "" : Url(HMACSHA256.HashData(Encoding.UTF8.GetBytes(JwtKey), Encoding.UTF8.GetBytes(content)));
            using var caller = server.WithToken(content + "." + signature);

            (await caller.MeAsync()).Expect(HttpStatusCode.Unauthorized, "forged JWT, " + algorithm);
            (await caller.GetAsync("/api/v1/projects")).Expect(HttpStatusCode.Unauthorized, "forged JWT, " + algorithm);
        }
    }

    [Fact, Trait("Rule", "A2.31"), Trait("Rule", "A2.3")]
    public async Task A2_31_Unusable_old_values_do_not_stop_the_start()
    {
        await using var app = await TestApp.StartAsync(new Dictionary<string, string?>
        {
            ["Jwt:Key"] = "short",
            ["Jwt:Issuer"] = "",
            ["Auth:Users"] = "not a list",
        });
        using var caller = new ApiCaller(app.CreateClient());

        (await caller.GetAsync("/health")).Expect(HttpStatusCode.OK, "the server runs");
        (await caller.PostAsync("/api/v1/auth/login", new { username = "somebody", password = "some pass phrase" }))
            .Expect(HttpStatusCode.Unauthorized, "the new sign-in answers");
    }

    private static string Part(object value) => Url(JsonSerializer.SerializeToUtf8Bytes(value));

    private static string Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    public sealed class OldSettingsServer : AccountServer
    {
        // The contract does not say how a user entry looked, so the likely field names are all present.
        protected override Dictionary<string, string?> Settings
        {
            get
            {
                var settings = new Dictionary<string, string?>
                {
                    ["Jwt:Key"] = JwtKey,
                    ["Jwt:Issuer"] = "old-issuer",
                    ["Jwt:Audience"] = "old-audience",
                };
                foreach (var (index, name) in new[] { (0, "old.user"), (1, RootName) })
                {
                    foreach (var key in new[] { "Username", "Name", "Email" })
                        settings[$"Auth:Users:{index}:{key}"] = name;
                    settings[$"Auth:Users:{index}:Password"] = OldPassword;
                    settings[$"Auth:Users:{index}:Role"] = "Admin";
                }
                return settings;
            }
        }
    }
}
