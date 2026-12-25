using System.Diagnostics;
using System.Net;
using System.Text.Json;
using BimPlatform.Tests.Support;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The project requests of the contract. Methods that return data expect success.</summary>
internal static class ProjectCalls
{
    private static readonly TimeSpan ParsingLimit = TimeSpan.FromSeconds(30);

    public static string PathOf(Guid projectId, string tail = "") => $"/api/v1/projects/{projectId}{tail}";

    /// <summary>Like <see cref="ApiCaller.SendAsync"/>, but an <see cref="UploadBody"/> goes as a multipart form.</summary>
    public static async Task<ApiResponse> SendAnyAsync(this ApiCaller caller, string method, string path, object? body)
    {
        if (body is not UploadBody upload) return await caller.SendAsync(method, path, body);
        using var request = new HttpRequestMessage(new HttpMethod(method), path) { Content = upload.ToHttpContent() };
        if (caller.Csrf is not null)
            request.Headers.TryAddWithoutValidation("X-CSRF", caller.Csrf);
        using var response = await caller.Client.SendAsync(request);
        return new ApiResponse($"{method} {path} (upload)", response, await response.Content.ReadAsStringAsync());
    }

    public static async Task<Guid> CreateProjectAsync(this ApiCaller caller, string name = "Project", string description = "")
    {
        var response = await caller.PostAsync("/api/v1/projects", new { name, description });
        response.Expect(HttpStatusCode.Created, "create a project");
        return response.Json.GetProperty("id").GetGuid();
    }

    public static async Task<JsonElement> ReadProjectAsync(this ApiCaller caller, Guid projectId) =>
        (await caller.GetAsync(PathOf(projectId))).Expect(HttpStatusCode.OK, "read the project").Json;

    public static async Task<List<JsonElement>> ListProjectsAsync(this ApiCaller caller) =>
        (await caller.GetAsync("/api/v1/projects")).Expect(HttpStatusCode.OK, "list the projects").Json.EnumerateArray().ToList();

    public static Task<ApiResponse> TryAddMemberAsync(this ApiCaller caller, Guid projectId, string username, string role) =>
        caller.PostAsync(PathOf(projectId, "/members"), new { username, role });

    public static async Task AddMemberAsync(this ApiCaller caller, Guid projectId, Account account, string role) =>
        (await caller.TryAddMemberAsync(projectId, account.Username, role)).Expect(HttpStatusCode.Created, "add a member");

    public static Task<ApiResponse> SetRoleAsync(this ApiCaller caller, Guid projectId, Account member, string role) =>
        caller.PutAsync(PathOf(projectId, $"/members/{member.UserId}"), new { role });

    public static Task<ApiResponse> RemoveMemberAsync(this ApiCaller caller, Guid projectId, Account member) =>
        caller.DeleteAsync(PathOf(projectId, $"/members/{member.UserId}"));

    public static async Task<List<JsonElement>> ListMembersAsync(this ApiCaller caller, Guid projectId) =>
        (await caller.GetAsync(PathOf(projectId, "/members"))).Expect(HttpStatusCode.OK, "list the members").Json.EnumerateArray().ToList();

    /// <summary>The members as "username role", in the order of the answer.</summary>
    public static async Task<List<string>> ListRolesAsync(this ApiCaller caller, Guid projectId) =>
        (await caller.ListMembersAsync(projectId))
        .Select(m => $"{m.GetProperty("username").GetString()} {m.GetProperty("role").GetString()}").ToList();

    /// <summary>Uploads a file and waits until the server has finished reading it.</summary>
    public static async Task<Guid> UploadSmallFileAsync(this ApiCaller caller, Guid projectId) =>
        await caller.UploadAsync(projectId, UploadBody.Small, expectedStatus: "Failed");

    public static async Task<Guid> UploadHouseAsync(this ApiCaller caller, Guid projectId) =>
        await caller.UploadAsync(projectId, new UploadBody("file", "house.ifc", await File.ReadAllBytesAsync(Fixtures.HouseV1)), "Parsed");

    public static async Task<Guid> FirstElementAsync(this ApiCaller caller, Guid projectId, Guid fileId) =>
        (await caller.GetAsync(PathOf(projectId, $"/ifc-files/{fileId}/model/elements"))).Expect(HttpStatusCode.OK, "list the elements")
        .Json.GetProperty("items")[0].GetProperty("id").GetGuid();

    private static async Task<Guid> UploadAsync(this ApiCaller caller, Guid projectId, UploadBody body, string expectedStatus)
    {
        var upload = await caller.SendAnyAsync("POST", PathOf(projectId, "/ifc-files"), body);
        var fileId = upload.Expect(HttpStatusCode.Created, "upload a file").Json.GetProperty("id").GetGuid();
        var time = Stopwatch.StartNew();
        while (true)
        {
            var file = await caller.GetAsync(PathOf(projectId, $"/ifc-files/{fileId}"));
            var status = file.Expect(HttpStatusCode.OK, "read the file").Json.GetProperty("status").GetString();
            if (status == expectedStatus) return fileId;
            if (status is "Parsed" or "Failed" || time.Elapsed > ParsingLimit)
                throw new XunitException($"Setup: the file should become {expectedStatus}, but {file}.");
            await Task.Delay(20);
        }
    }
}
