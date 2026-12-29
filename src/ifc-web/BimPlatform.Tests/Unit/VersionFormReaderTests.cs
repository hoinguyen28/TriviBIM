using BimPlatform.API.Requests.Uploads;
using BimPlatform.Application.Common.Exceptions;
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

    [Fact]
    public async Task Body_that_is_far_too_large_is_read_to_its_end_before_it_is_refused()
    {
        var body = new MemoryStream(new byte[3 * 1024 * 1024]);
        var request = new DefaultHttpContext().Request;
        request.ContentType = "multipart/form-data; boundary=x";
        request.ContentLength = body.Length;
        request.Body = body;
        var reader = new VersionFormReader(new FileReceiver(null!, null!, null!, null!), new UploadLimit(1));

        var read = () => reader.ReadAsync(request, CancellationToken.None);

        await read.Should().ThrowAsync<FileTooLargeException>();
        body.Position.Should().Be(body.Length);
    }

    [Theory]
    [InlineData("a\r\nb", "a\nb")]
    [InlineData("a\nb", "a\nb")]
    public async Task Line_break_in_a_note_is_one_character(string sent, string expected)
    {
        var form = await ReadNoteAsync(sent);

        form.Note.Should().Be(expected);
    }

    [Fact]
    public async Task Note_of_many_line_breaks_stays_too_long()
    {
        var form = await ReadNoteAsync(string.Concat(Enumerable.Repeat("\r\n", 1001)));

        form.Note.Should().HaveLength(1001);
    }

    [Fact]
    public async Task Refused_form_is_read_to_its_end()
    {
        var file = "Content-Disposition: form-data; name=\"file\"; filename=\"a.ifc\"\r\n\r\n";
        var body = Body($"--x\r\nContent-Disposition: form-data; name=\"note\"\r\nBroken header\r\n\r\n\r\n--x\r\n{file}{new string('x', 200_000)}\r\n--x--\r\n");

        var read = () => ReadAsync(body);

        await read.Should().ThrowAsync<IncompleteUploadException>();
        body.Position.Should().Be(body.Length);
    }

    private static Task<VersionForm> ReadNoteAsync(string note)
        => ReadAsync(Body($"--x\r\nContent-Disposition: form-data; name=\"note\"\r\n\r\n{note}\r\n--x--\r\n"));

    private static MemoryStream Body(string text) => new(System.Text.Encoding.UTF8.GetBytes(text));

    private static Task<VersionForm> ReadAsync(Stream body)
    {
        var request = new DefaultHttpContext().Request;
        request.ContentType = "multipart/form-data; boundary=x";
        request.ContentLength = body.Length;
        request.Body = body;
        return new VersionFormReader(new FileReceiver(null!, null!, null!, null!), new UploadLimit(1_000_000)).ReadAsync(request, CancellationToken.None);
    }
}
