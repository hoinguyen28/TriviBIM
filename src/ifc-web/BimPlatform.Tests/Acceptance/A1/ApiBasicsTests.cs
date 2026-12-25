using System.Net;
using System.Net.Http.Headers;
using System.Text;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.Extensions.DependencyInjection;

namespace BimPlatform.Tests.Acceptance.A1;

public sealed class ApiBasicsTests(ApiBasicsTests.Server server) : IClassFixture<ApiBasicsTests.Server>
{
    private const string ViewerMarker = "a1-viewer-page";

    [Fact, Trait("Rule", "A1.9")]
    public async Task A1_9_Projects_without_sign_in_returns_401()
    {
        using var client = server.App.CreateClient();

        using var response = await client.GetAsync("/api/v1/projects");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact, Trait("Rule", "A1.9")]
    public async Task A1_9_Projects_with_an_invalid_token_returns_401()
    {
        using var client = server.App.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-token");

        using var response = await client.GetAsync("/api/v1/projects");

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact, Trait("Rule", "A1.9")]
    public async Task A1_9_Every_data_endpoint_without_sign_in_returns_401()
    {
        using var client = server.App.CreateClient();
        var requests = DataEndpoints().ToList();
        requests.Should().NotBeEmpty();

        var wrong = new List<string>();
        foreach (var (method, path, contentType) in requests)
        {
            using var request = new HttpRequestMessage(new HttpMethod(method), path);
            if (method is not ("GET" or "HEAD"))
            {
                request.Content = new StringContent("{}", Encoding.UTF8);
                request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
            }
            using var response = await client.SendAsync(request);
            if (response.StatusCode != HttpStatusCode.Unauthorized)
                wrong.Add($"{method} {path} -> {(int)response.StatusCode}");
        }

        wrong.Should().BeEmpty();
    }

    [Theory, Trait("Rule", "A1.10")]
    [InlineData("GET", "/api/does-not-exist")]
    [InlineData("GET", "/api/does-not-exist/index.html")]
    [InlineData("GET", "/api/v1/does-not-exist")]
    [InlineData("GET", "/api/v1/does-not-exist/deeper?x=1")]
    [InlineData("GET", "/api/v99/projects")]
    [InlineData("POST", "/api/v1/does-not-exist")]
    [InlineData("DELETE", "/api/does-not-exist")]
    public async Task A1_10_Unknown_api_path_returns_404_and_not_the_viewer(string method, string path)
    {
        using var client = server.App.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        request.Headers.Accept.ParseAdd("text/html,application/xhtml+xml,*/*;q=0.8");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType?.MediaType.Should().NotBe("text/html");
        (await response.Content.ReadAsStringAsync()).Should().NotContain(ViewerMarker);
    }

    // Read from the running router so that endpoints added later are covered. Sign-in endpoints are not data endpoints.
    private IEnumerable<(string Method, string Path, string ContentType)> DataEndpoints() =>
        from endpoint in server.App.Services.GetServices<EndpointDataSource>().SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()
        let path = PathOf(endpoint.RoutePattern)
        where path.StartsWith("/api/v1/", StringComparison.OrdinalIgnoreCase)
              && !path.StartsWith("/api/v1/auth/", StringComparison.OrdinalIgnoreCase)
              && !endpoint.RoutePattern.Parameters.Any(p => p.IsCatchAll)
        from method in endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"]
        select (method, path, ContentTypeOf(endpoint));

    private static string ContentTypeOf(RouteEndpoint endpoint)
    {
        var type = endpoint.Metadata.GetMetadata<IAcceptsMetadata>()?.ContentTypes.FirstOrDefault() ?? "application/json";
        return type.StartsWith("multipart/") ? type + "; boundary=a1" : type;
    }

    private static string PathOf(RoutePattern pattern) =>
        "/" + string.Join('/', pattern.PathSegments.Select(s => string.Concat(s.Parts.Select(part => part switch
        {
            RoutePatternLiteralPart literal => literal.Content,
            RoutePatternSeparatorPart separator => separator.Content,
            RoutePatternParameterPart parameter => SampleValue(parameter),
            _ => "",
        }))));

    private static string SampleValue(RoutePatternParameterPart parameter)
    {
        var constraints = parameter.ParameterPolicies.Select(p => p.Content).ToList();
        return constraints.Contains("int") || constraints.Contains("long") ? "1" : Guid.Empty.ToString();
    }

    public sealed class Server : IAsyncLifetime
    {
        private readonly string _webRoot = Path.Combine(Path.GetTempPath(), "bimplatform-a1-web-" + Guid.NewGuid().ToString("N"));

        public TestApp App { get; private set; } = null!;

        // The built viewer is not in the repository; without a page the 404 rule could pass for the wrong reason.
        public async Task InitializeAsync()
        {
            foreach (var folder in new[] { _webRoot, Path.Combine(_webRoot, "viewer") })
            {
                Directory.CreateDirectory(folder);
                await File.WriteAllTextAsync(Path.Combine(folder, "index.html"), $"<!doctype html><title>{ViewerMarker}</title>");
            }
            App = await TestApp.StartAsync(new Dictionary<string, string?> { ["webroot"] = _webRoot });
        }

        public async Task DisposeAsync()
        {
            if (App is not null)
                await App.DisposeAsync();
            Directory.Delete(_webRoot, recursive: true);
        }
    }
}
