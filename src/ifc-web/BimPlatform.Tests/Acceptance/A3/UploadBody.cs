using System.Net.Http.Headers;
using System.Text;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>One file in a multipart form.</summary>
internal sealed record UploadBody(string Field, string FileName, byte[] Content)
{
    /// <summary>Accepted by the upload, which does not look inside the file. Reading it fails quickly, without a model.</summary>
    public static readonly UploadBody Small = new("file", "small.ifc", Encoding.ASCII.GetBytes("no model"));

    public HttpContent ToHttpContent()
    {
        var file = new ByteArrayContent(Content);
        file.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        return new MultipartFormDataContent { { file, Field, FileName } };
    }
}
