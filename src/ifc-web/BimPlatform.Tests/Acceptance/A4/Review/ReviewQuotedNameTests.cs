using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>Rule 13 for a quote in the plain <c>filename</c>. The other tests send quotes only in <c>filename*</c>.</summary>
[Collection(A4Collection.Name)]
public sealed class ReviewQuotedNameTests(ProjectServer server)
{
    private const string Name = "wall 6\" thick.ifc";

    [Theory, Trait("Rule", "A4.13")]
    [InlineData("filename=\"wall 6\\\" thick.ifc\"")] // A quoted string of RFC 7578 and RFC 9110, as curl and other clients send it.
    [InlineData("filename=\"wall 6%22 thick.ifc\"")] // As all browsers send it (HTML standard, multipart/form-data).
    public async Task A4_13_Name_with_a_quote_is_kept(string parameter)
    {
        var model = await server.NewModelAsync();

        var version = await model.UploadAsync(UploadBody.Small with { RawFileName = parameter });

        version.GetProperty("fileName").GetString().Should().Be(Name);
        (await model.DownloadAsync(version.GetProperty("id").GetGuid())).Name.Should().Be(Name);
    }
}
