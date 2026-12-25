using System.Net;
using System.Text;
using System.Text.Json;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance;

/// <summary>One client of the API. Sends "X-CSRF: 1" unless <see cref="Csrf"/> is changed.</summary>
public sealed class ApiCaller(HttpClient client) : IDisposable
{
    private static readonly JsonSerializerOptions Web = new(JsonSerializerDefaults.Web);

    public HttpClient Client { get; } = client;
    public string? Csrf { get; set; } = "1";

    /// <summary>The session cookie as it was at sign-in, in the form of a Cookie header.</summary>
    public string Cookie { get; set; } = "";

    public Task<ApiResponse> GetAsync(string path) => SendAsync("GET", path);
    public Task<ApiResponse> PostAsync(string path, object? body = null) => SendAsync("POST", path, body);
    public Task<ApiResponse> PutAsync(string path, object? body = null) => SendAsync("PUT", path, body);
    public Task<ApiResponse> DeleteAsync(string path) => SendAsync("DELETE", path);
    public Task<ApiResponse> MeAsync() => GetAsync("/api/v1/auth/me");

    /// <summary>A string body is sent as it is; any other body is serialized.</summary>
    public async Task<ApiResponse> SendAsync(string method, string path, object? body = null,
        params (string Name, string Value)[] headers)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        var json = body as string ?? (body is null ? null : JsonSerializer.Serialize(body, Web));
        if (json is not null)
            request.Content = new StringContent(json, Encoding.UTF8, "application/json");
        if (Csrf is not null)
            request.Headers.TryAddWithoutValidation("X-CSRF", Csrf);
        foreach (var (name, value) in headers)
            request.Headers.TryAddWithoutValidation(name, value);

        using var response = await Client.SendAsync(request);
        var result = new ApiResponse($"{method} {path}", response, await response.Content.ReadAsStringAsync());
        if (body is not null and not string)
            result.ExpectNoPasswordFrom(json!);
        return result;
    }

    public void Dispose() => Client.Dispose();
}

public sealed class ApiResponse
{
    private readonly string _request;

    public ApiResponse(string request, HttpResponseMessage response, string body)
    {
        _request = request;
        Status = response.StatusCode;
        Body = body;
        ContentType = response.Content.Headers.ContentType?.MediaType;
        SetCookies = response.Headers.TryGetValues("Set-Cookie", out var cookies) ? cookies.ToList() : [];
        Headers = response.Headers.Concat(response.Content.Headers)
            .Select(h => $"{h.Key}: {string.Join(", ", h.Value)}")
            .Where(h => !h.StartsWith("Date:") && !h.StartsWith("Content-Length:"))
            .Order(StringComparer.Ordinal).ToList();
        HasLocation = response.Headers.Location is not null;
    }

    public HttpStatusCode Status { get; }
    public string Body { get; }
    public string? ContentType { get; }
    public IReadOnlyList<string> SetCookies { get; }
    public IReadOnlyList<string> Headers { get; }
    public bool HasLocation { get; }

    public string CookiePairs => string.Join("; ", SetCookies.Select(c => c.Split(';')[0]).Where(c => !c.EndsWith('=')));

    public JsonElement Json
    {
        get
        {
            try
            {
                using var document = JsonDocument.Parse(Body);
                return document.RootElement.Clone();
            }
            catch (JsonException)
            {
                throw new XunitException($"{this} is not JSON.");
            }
        }
    }

    /// <summary>The body without the per-request trace id that ASP.NET Core can add to problem details.</summary>
    public string BodyWithoutTraceId => Body.Length == 0 || Json.ValueKind != JsonValueKind.Object
        ? Body
        : string.Join("\n", Json.EnumerateObject().Where(p => p.Name != "traceId").Select(p => p.ToString()));

    public ApiResponse Expect(HttpStatusCode expected, string purpose)
    {
        if (Status != expected)
            throw new XunitException($"Expected {(int)expected} ({purpose}), but {this}.");
        return this;
    }

    public ApiResponse ExpectProblem(HttpStatusCode expected, string purpose)
    {
        Expect(expected, purpose);
        if (ContentType != "application/problem+json")
            throw new XunitException($"Expected application/problem+json ({purpose}), but got '{ContentType}': {this}.");
        return this;
    }

    public ApiResponse ExpectFieldError(string field, string purpose)
    {
        ExpectProblem(HttpStatusCode.UnprocessableEntity, purpose);
        if (!Json.TryGetProperty("errors", out var errors) || errors.ValueKind != JsonValueKind.Object || !errors.TryGetProperty(field, out _))
            throw new XunitException($"Expected an 'errors' object with the key '{field}' ({purpose}), but {this}.");
        return this;
    }

    /// <summary>No response may repeat a password it was sent, so this runs for every request with a JSON body.</summary>
    public void ExpectNoPasswordFrom(string requestJson)
    {
        using var document = JsonDocument.Parse(requestJson);
        if (document.RootElement.ValueKind != JsonValueKind.Object) return;
        foreach (var field in document.RootElement.EnumerateObject())
        {
            if (!field.Name.Contains("password", StringComparison.OrdinalIgnoreCase)) continue;
            if (field.Value.ValueKind != JsonValueKind.String || field.Value.GetString() is not { Length: >= 6 } secret) continue;
            if (Body.Contains(secret, StringComparison.Ordinal) || Body.Contains(JsonSerializer.Serialize(secret).Trim('"'), StringComparison.Ordinal))
                throw new XunitException($"The response repeats the password from the field '{field.Name}': {this}.");
        }
    }

    public override string ToString() =>
        $"{_request} returned {(int)Status} {(Body.Length > 600 ? Body[..600] + "..." : Body)}";
}
