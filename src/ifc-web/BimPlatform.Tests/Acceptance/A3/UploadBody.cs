using System.Net.Http.Headers;
using System.Text;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>One file in a multipart form, with an optional note.</summary>
public sealed record UploadBody(string Field, string FileName, byte[] Content)
{
    /// <summary>A new valid file that the server reads quickly. It has no elements.</summary>
    public static UploadBody Small => Of(IfcText.Small());

    /// <summary>A house with 48 elements and 2 rooms, which are elements too since A5.</summary>
    public static UploadBody House => new("file", "house.ifc", File.ReadAllBytes(Fixtures.HouseV1));

    public string? Note { get; init; }

    public bool NoteComesFirst { get; init; }

    /// <summary>The file name parameter as it goes over the line, for forms that the .NET client does not write.</summary>
    public string? RawFileName { get; init; }

    public static UploadBody Of(byte[] content) => new("file", "small.ifc", content);

    public HttpContent ToHttpContent()
    {
        var form = new MultipartFormDataContent { HeaderEncodingSelector = (_, _) => Encoding.UTF8 };
        if (NoteComesFirst) AddNote(form);
        AddFile(form);
        if (!NoteComesFirst) AddNote(form);
        return form;
    }

    private void AddNote(MultipartFormDataContent form)
    {
        if (Note is not null) form.Add(new StringContent(Note, Encoding.UTF8), "note");
    }

    private void AddFile(MultipartFormDataContent form)
    {
        var file = new ByteArrayContent(Content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        if (RawFileName is null)
        {
            form.Add(file, Field, FileName);
            return;
        }
        file.Headers.TryAddWithoutValidation("Content-Disposition", $"form-data; name=\"{Field}\"; {RawFileName}");
        form.Add(file);
    }
}
