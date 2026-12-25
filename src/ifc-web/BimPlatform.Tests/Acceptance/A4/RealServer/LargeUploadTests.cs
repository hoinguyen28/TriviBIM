using System.Net;
using System.Text.Json;
using BimPlatform.Tests.Acceptance.A4.Running;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.RealServer;

/// <summary>Rule 16 without the setting.</summary>
[Collection(RealServerCollection.Name)]
public sealed class LargeUploadTests(RealServerFixture server)
{
    // Over the usual limits of ASP.NET Core: 30,000,000 bytes for a request and 128 MiB for a part of a form.
    private const long Size = 135_000_000;

    [Fact, Trait("Rule", "A4.16")]
    public async Task A4_16_File_over_the_usual_limits_of_the_web_server_is_accepted_without_the_setting()
    {
        var model = await server.NewModelAsync();
        using var form = new MultipartFormDataContent { { new LargeContent(Size), "file", "large.ifc" } };

        using var response = await model.Caller.Client.PostAsync(model.PathOf("/versions"), form);

        var text = await response.Content.ReadAsStringAsync();
        response.StatusCode.Should().Be(HttpStatusCode.Created, "{0}", text);
        JsonDocument.Parse(text).RootElement.GetProperty("sizeInBytes").GetInt64().Should().Be(Size);
        await DeletionScope.Project.DeleteAsync(model);
    }
}
