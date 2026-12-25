using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The endpoints a running server has, as "METHOD /path/{}": parameter names and constraints do not matter.</summary>
internal static partial class ServerEndpoints
{
    public static List<string> List(IServiceProvider services) =>
        (from endpoint in services.GetServices<EndpointDataSource>().SelectMany(s => s.Endpoints).OfType<RouteEndpoint>()
         from method in endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["ANY"]
         select Normalize(method, endpoint.RoutePattern.RawText ?? "")).Distinct().Order(StringComparer.Ordinal).ToList();

    public static string Normalize(string method, string path) =>
        method.ToUpperInvariant() + " /" + Parameter().Replace(path.Trim('/').ToLowerInvariant(), "{}");

    [GeneratedRegex(@"\{[^/]*\}")]
    private static partial Regex Parameter();
}
