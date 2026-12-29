using System.Text;
using BimPlatform.Application.Common.Exceptions;
using BimPlatform.Application.ModelVersions.Rules;
using BimPlatform.Application.ModelVersions.Services;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Net.Http.Headers;

namespace BimPlatform.API.Requests.Uploads;

/// <summary>Reads the fields <c>file</c> and <c>note</c> in any order and stores the file while it arrives.</summary>
public class VersionFormReader(FileReceiver receiver, UploadLimit limit)
{
    private const string FileField = "file";
    private const string NoteField = "note";

    // For everything in the form that is not the file.
    private const int MaxOverheadBytes = 1024 * 1024;

    // RFC 2046 allows 70.
    private const int MaxBoundaryLength = 128;

    public async Task<VersionForm> ReadAsync(HttpRequest request, CancellationToken ct)
    {
        var parts = new MultipartReader(BoundaryOf(request), request.Body);
        var maxBodyBytes = Math.Min(limit.MaxFileBytes, long.MaxValue - MaxOverheadBytes) + MaxOverheadBytes;
        var isTooLarge = request.ContentLength > maxBodyBytes;
        if (request.HttpContext.Features.Get<IHttpMaxRequestBodySizeFeature>() is { IsReadOnly: false } size)
            size.MaxRequestBodySize = isTooLarge ? null : maxBodyBytes;
        if (isTooLarge)
        {
            await SkipRestAsync(request, ct);
            throw new FileTooLargeException(limit.MaxFileBytes);
        }

        var form = new VersionForm();
        try
        {
            while (await FromRequestAsync(() => parts.ReadNextSectionAsync(ct)) is { } part)
                await ReadPartAsync(part, form, ct);
            return form;
        }
        catch
        {
            form.Dispose();
            await SkipRestAsync(request, ct);
            throw;
        }
    }

    // Browsers read an answer only after they have sent everything; an earlier one looks like a lost connection.
    private static async Task SkipRestAsync(HttpRequest request, CancellationToken ct)
    {
        try
        {
            await request.Body.CopyToAsync(Stream.Null, ct);
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException)
        {
            // The sender is gone or sends too much: the refusal that follows says what matters.
        }
    }

    // Not around the receiver: its errors can come from the storage, which is not the sender's fault.
    private static async Task<T> FromRequestAsync<T>(Func<Task<T>> read)
    {
        try
        {
            return await read();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException)
        {
            throw new IncompleteUploadException(ex);
        }
    }

    private async Task ReadPartAsync(MultipartSection part, VersionForm form, CancellationToken ct)
    {
        if (part.GetContentDispositionHeader() is not { } header)
            return;

        var name = HeaderUtilities.RemoveQuotes(header.Name);
        if (name.Equals(FileField, StringComparison.OrdinalIgnoreCase) && header.IsFileDisposition())
        {
            if (form.File is not null)
                throw new ValidationException(FileField, "Send one file at a time.");
            form.FileName = UploadedFileName.WithoutPath(FileNameOf(header));
            form.File = await receiver.ReceiveAsync(part.Body, ct);
        }
        else if (name.Equals(NoteField, StringComparison.OrdinalIgnoreCase))
            form.Note = await FromRequestAsync(() => ReadNoteAsync(part.Body, ct));
    }

    // Browsers send a quote as %22, other clients as \". Other backslashes stay, because old clients send plain Windows paths.
    private static string FileNameOf(ContentDispositionHeaderValue header)
        => header.FileNameStar.HasValue
            ? header.FileNameStar.ToString()
            : HeaderUtilities.RemoveQuotes(header.FileName).ToString().Replace("\\\"", "\"").Replace("%22", "\"");

    // Forms send a line break as two characters, but it was typed as one.
    // One character more than allowed is enough to see that a note is too long, even if all are line breaks.
    private static async Task<string> ReadNoteAsync(Stream body, CancellationToken ct)
    {
        using var reader = new StreamReader(body, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, leaveOpen: true);
        var text = new char[2 * ModelVersionRules.MaxNoteLength + 2];
        return new string(text, 0, await reader.ReadBlockAsync(text, ct)).Replace("\r\n", "\n");
    }

    private static string BoundaryOf(HttpRequest request)
    {
        if (!MediaTypeHeaderValue.TryParse(request.ContentType, out var type) || !type.MediaType.Equals("multipart/form-data", StringComparison.OrdinalIgnoreCase))
            throw new BadHttpRequestException("The upload must be a form.", StatusCodes.Status415UnsupportedMediaType);
        var boundary = HeaderUtilities.RemoveQuotes(type.Boundary).ToString();
        return boundary.Length is > 0 and <= MaxBoundaryLength
            ? boundary
            : throw new BadHttpRequestException("The form has no usable boundary.");
    }
}
