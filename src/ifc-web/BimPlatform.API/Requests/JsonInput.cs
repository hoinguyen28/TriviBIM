using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Formatters;

namespace BimPlatform.API.Requests;

public static class JsonInput
{
    // JSON is UTF-8. The formatter's UTF-16 decoder throws on broken input instead of reporting an invalid body.
    public static void AcceptUtf8Only(MvcOptions options)
    {
        foreach (var formatter in options.InputFormatters.OfType<SystemTextJsonInputFormatter>())
            formatter.SupportedEncodings.Remove(formatter.SupportedEncodings.Single(e => e is UnicodeEncoding));
    }
}
