using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Files;

/// <summary>Rule 15 for the files of <see cref="ContentCases"/>.</summary>
[Collection(A4Collection.Name)]
public sealed class ContentCheckTests(ProjectServer server)
{
    public static TheoryData<string> Accepted => [.. ContentCases.Accepted.Keys];
    public static TheoryData<string> Refused => [.. ContentCases.Refused.Keys];

    [Theory, Trait("Rule", "A4.15"), Trait("Rule", "A4.13")]
    [MemberData(nameof(Accepted))]
    public async Task A4_15_Ifc_file_is_accepted_and_not_changed(string kind)
    {
        var model = await server.NewModelAsync();
        var content = ContentCases.Accepted[kind]();

        var version = (await model.TryUploadAsync(UploadBody.Of(content))).Expect(HttpStatusCode.Created, kind).Json;

        (await model.DownloadAsync(version.GetProperty("id").GetGuid())).Has(content).Should().BeTrue();
    }

    [Theory, Trait("Rule", "A4.15"), Trait("Rule", "A4.18")]
    [MemberData(nameof(Refused))]
    public async Task A4_15_Other_file_is_a_field_error_and_stores_nothing(string kind)
    {
        var model = await server.NewModelAsync();
        var files = StoredFiles.Remember(server.App);

        (await model.TryUploadAsync(UploadBody.Of(ContentCases.Refused[kind]()))).ExpectFieldError("file", kind);

        (await model.ListVersionsAsync()).Should().BeEmpty();
        await files.ExpectNothingNewAsync("refused");
    }
}
