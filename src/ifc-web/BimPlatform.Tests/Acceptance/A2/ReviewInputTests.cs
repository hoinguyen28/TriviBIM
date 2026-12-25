using System.Net;
using System.Net.Http.Headers;
using System.Text;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A2;

/// <summary>Required fields, NUL characters and text that is not valid Unicode.</summary>
public sealed class ReviewInputTests(AccountServer server) : IClassFixture<AccountServer>
{
    private const string GoodPassword = "good pass phrase";

    [Theory, Trait("Rule", "A2.26")]
    [InlineData("username", true)]
    [InlineData("username", false)]
    [InlineData("displayName", true)]
    [InlineData("displayName", false)]
    [InlineData("password", true)]
    [InlineData("password", false)]
    [InlineData("isAdmin", true)]
    [InlineData("isAdmin", false)]
    public async Task A2_26_Every_field_is_required_on_create(string field, bool sendNull)
    {
        using var admin = await server.SignInAsRootAsync();
        var before = (await AccountServer.ListUsersAsync(admin)).Count;
        var body = new Dictionary<string, object?>
        {
            ["username"] = AccountServer.NewName(), ["displayName"] = "Somebody", ["password"] = GoodPassword, ["isAdmin"] = false,
        };
        if (sendNull) body[field] = null;
        else body.Remove(field);

        (await admin.PostAsync("/api/v1/users", body)).ExpectFieldError(field, "a required field is missing");

        (await AccountServer.ListUsersAsync(admin)).Should().HaveCount(before);
    }

    [Theory, Trait("Rule", "A2.6"), Trait("Rule", "A2.16")]
    [InlineData("nul\0name")]
    [InlineData("\0")]
    [InlineData("name\0")]
    [InlineData(" \0 ")]
    public async Task A2_6_and_16_Nul_in_display_and_device_names_is_a_field_error(string name)
    {
        using var admin = await server.SignInAsRootAsync();
        var user = await AccountServer.CreateAccountAsync(admin);

        (await admin.PostAsync("/api/v1/users",
                new { username = AccountServer.NewName(), displayName = name, password = GoodPassword, isAdmin = false }))
            .ExpectFieldError("displayName", "create");
        (await admin.PutAsync($"/api/v1/users/{user.UserId}", new { displayName = name, isAdmin = false, isDisabled = false }))
            .ExpectFieldError("displayName", "update");
        (await server.TryTokenAsync(user.Username, user.Password, name)).ExpectFieldError("deviceName", "token");
    }

    [Fact, Trait("Rule", "A2.5"), Trait("Rule", "A2.6"), Trait("Rule", "A2.16")]
    public async Task Half_a_surrogate_pair_is_a_client_error()
    {
        using var admin = await server.SignInAsRootAsync();
        const string half = "\\ud800 long enough";

        foreach (var (path, body) in new[]
                 {
                     ("/api/v1/users", $$"""{"username":"half.a","displayName":"{{half}}","password":"good pass phrase","isAdmin":false}"""),
                     ("/api/v1/users", $$"""{"username":"half.b","displayName":"b","password":"{{half}}","isAdmin":false}"""),
                     ("/api/v1/auth/login", $$"""{"username":"{{half}}","password":"{{half}}"}"""),
                     ("/api/v1/auth/token", $$"""{"username":"Root.Admin","password":"root admin pass phrase 1","deviceName":"{{half}}"}"""),
                 })
            ((int)(await admin.PostAsync(path, body)).Status).Should().BeOneOf([400, 401, 422], "{0} {1}", path, body);
    }

    [Theory, Trait("Rule", "A2.13")]
    [InlineData("application/json")]
    [InlineData("application/json; charset=utf-16")]
    [InlineData("application/json; charset=nothing")]
    public async Task Bytes_that_are_not_text_are_a_client_error(string contentType)
    {
        using var client = server.App.CreateClient();
        using var content = new ByteArrayContent(
            [.. Encoding.ASCII.GetBytes("{\"username\":\"Root.Admin\",\"password\":\"\u0020"), 0xC3, 0x28, 0xFF, .. Encoding.ASCII.GetBytes("\"}")]);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        client.DefaultRequestHeaders.Add("X-CSRF", "1");

        using var response = await client.PostAsync("/api/v1/auth/login", content);

        ((int)response.StatusCode).Should().BeInRange(400, 499);
    }
}
