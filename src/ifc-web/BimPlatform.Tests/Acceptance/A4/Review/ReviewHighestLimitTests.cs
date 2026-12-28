using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>Rule 16: the largest whole number is a limit too. Only a real web server has a limit of its own to set.</summary>
public sealed class ReviewHighestLimitTests
{
    [Fact, Trait("Rule", "A4.16")]
    public async Task A4_16_Upload_works_with_the_highest_limit()
    {
        await using var app = await TestApp.CreateAsync(new Dictionary<string, string?> { ["Storage:MaxUploadBytes"] = long.MaxValue.ToString() });
        await AccountServer.CreateAdminAsync(app, AccountServer.RootName, AccountServer.RootPassword);
        await using var process = await ServerProcess.StartAsync(app);
        using var anonymous = new ApiCaller(new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = process.Address });
        var cookie = (await anonymous.PostAsync("/api/v1/auth/login", new { username = AccountServer.RootName, password = AccountServer.RootPassword }))
            .Expect(HttpStatusCode.OK, "setup: sign in").CookiePairs;
        using var root = new ApiCaller(new HttpClient(new HttpClientHandler { UseCookies = false }) { BaseAddress = process.Address });
        root.Client.DefaultRequestHeaders.TryAddWithoutValidation("Cookie", cookie);
        var model = await ModelClient.CreateAsync(root, await root.CreateProjectAsync());

        (await model.TryUploadAsync(UploadBody.Small)).Expect(HttpStatusCode.Created, "a small file under a very high limit");
    }
}
