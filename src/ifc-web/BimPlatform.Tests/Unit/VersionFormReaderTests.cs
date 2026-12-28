using BimPlatform.API.Requests.Uploads;
using BimPlatform.Application.ModelVersions.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Http;

namespace BimPlatform.Tests.Unit;

public sealed class VersionFormReaderTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(129)]
    [InlineData(5000)]
    public async Task Unusable_boundary_is_the_fault_of_the_sender(int length)
    {
        var request = new DefaultHttpContext().Request;
        request.ContentType = $"multipart/form-data; boundary=\"{new string('x', length)}\"";
        var reader = new VersionFormReader(new FileReceiver(null!, null!, null!, null!), new UploadLimit(1));

        var read = () => reader.ReadAsync(request, CancellationToken.None);

        (await read.Should().ThrowAsync<BadHttpRequestException>()).Which.StatusCode.Should().Be(400);
    }
}
