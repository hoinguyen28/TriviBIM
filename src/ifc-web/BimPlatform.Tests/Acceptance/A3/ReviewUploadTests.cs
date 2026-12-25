using System.Net;
using System.Text;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Upload requests that are not the well-formed multipart form of the other tests.</summary>
[Collection(A3Collection.Name)]
public sealed class ReviewUploadTests(ProjectServer server)
{
    private const string UploadPath = AccessMatrix.Project + "/models/{modelId}/versions";

    [Theory, Trait("Rule", "A3.3"), Trait("Rule", "A3.7")]
    [InlineData(null)]
    [InlineData("application/json")]
    public async Task A3_7_Upload_without_a_form_is_403_for_a_viewer_and_no_404_for_the_manager(string? contentType)
    {
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        var path = project.Fill(UploadPath);

        var viewer = await PostAsync(cast[Who.Viewer][0].Caller, path, contentType);
        var manager = await PostAsync(cast.ManagerSession, path, contentType);

        viewer.Status.Should().Be(HttpStatusCode.Forbidden, "a member without the right gets 403 whatever the content is: {0}", viewer);
        manager.Status.Should().NotBe(HttpStatusCode.NotFound, "the project and the address exist: {0}", manager);
    }

    [Theory, Trait("Rule", "A3.7"), Trait("Rule", "A1.9")]
    [InlineData(null)]
    [InlineData("application/json")]
    public async Task A3_7_Upload_without_a_form_and_without_sign_in_is_401(string? contentType)
    {
        using var nobody = server.Accounts.Anonymous();

        var response = await PostAsync(nobody, ProjectIds.Unknown().Fill(UploadPath), contentType);

        response.Expect(HttpStatusCode.Unauthorized, "a known address without a sign-in");
    }

    [Theory, Trait("Rule", "A3.16"), Trait("Rule", "A4.14")]
    [InlineData("too long")]
    [InlineData("NUL")]
    public async Task A3_16_File_name_that_cannot_be_stored_is_a_field_error_and_stores_nothing(string kind)
    {
        var model = await server.NewModelAsync();
        // The client library refuses a NUL in a header value, so the NUL goes in the encoded form of RFC 5987.
        var disposition = kind == "NUL" ? "filename*=UTF-8''nul%00name.ifc" : $"filename=\"{new string('n', 497)}.ifc\"";
        var files = StoredFiles.Remember(server.App);

        var response = await PostAsync(model.Caller, model.PathOf("/versions"), "multipart/form-data; boundary=b",
            $"--b\r\nContent-Disposition: form-data; name=\"file\"; {disposition}\r\nContent-Type: application/octet-stream\r\n\r\n{IfcText.Text()}\r\n--b--\r\n");

        response.ExpectFieldError("file", "the name is " + kind);
        (await model.ListVersionsAsync()).Should().BeEmpty();
        await files.ExpectNothingNewAsync("refused");
    }

    [Fact, Trait("Rule", "A3.16"), Trait("Rule", "A4.14")]
    public async Task A3_16_File_name_of_500_characters_is_accepted()
    {
        var model = await server.NewModelAsync();

        (await model.TryUploadAsync(UploadBody.Small with { FileName = new string('n', 496) + ".ifc" }))
            .Expect(HttpStatusCode.Created, "the longest name the database can hold");
    }

    [Theory, Trait("Rule", "A3.16")]
    [InlineData("multipart/form-data")]
    [InlineData("multipart/form-data; boundary=other")]
    public async Task A3_16_Broken_form_is_a_client_error(string contentType)
    {
        var model = await server.NewModelAsync();

        var response = await PostAsync(model.Caller, model.PathOf("/versions"), contentType, "--b\r\nbroken");

        ((int)response.Status).Should().BeInRange(400, 499, "{0}", response);
    }

    private static async Task<ApiResponse> PostAsync(ApiCaller caller, string path, string? contentType, string body = "{}")
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
        request.Headers.TryAddWithoutValidation("X-CSRF", "1");
        if (contentType is not null)
        {
            request.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
            request.Content.Headers.TryAddWithoutValidation("Content-Type", contentType);
        }
        using var response = await caller.Client.SendAsync(request);
        return new ApiResponse($"POST {path} ({contentType ?? "no body"})", response, await response.Content.ReadAsStringAsync());
    }
}
