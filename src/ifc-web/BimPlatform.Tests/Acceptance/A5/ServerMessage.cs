using System.Text.Json;
using System.Text.RegularExpressions;
using BimPlatform.Tests.Support;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5;

/// <summary>Rule 9: what an error message for the user must be and must not contain.</summary>
internal static partial class ServerMessage
{
    /// <summary>The message of a failed version, after a check that it is one for the user.</summary>
    public static string Of(JsonElement version, TestApp app)
    {
        version.GetProperty("status").GetString().Should().Be("Failed", "{0}", version);
        var message = version.GetProperty("parseErrorMessage").GetString();

        message.Should().NotBeNullOrWhiteSpace();
        message!.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length.Should().BeGreaterThan(2, "it is a sentence: {0}", message);
        ExpectNoDetails(message, app);
        return message;
    }

    public static void ExpectNoDetails(string message, TestApp app)
    {
        Details().Match(message).Value.Should().BeEmpty("this is no text for the user: {0}", message);
        foreach (var part in app.StoragePath.Split(Path.DirectorySeparatorChar).Where(p => p.Length > 5))
            message.Should().NotContain(part, "it is a folder of the server");
        message.Should().NotContain(ReadingGate.DatabaseText);
    }

    // Paths, names of classes and libraries, codes of the database, and lines of a stack trace.
    [GeneratedRegex(@"[A-Za-z]:[\\/]|[\\/]\w+[\\/]|\w+Exception\b|\b(Xbim|Npgsql|Microsoft|System|BimPlatform|EntityFramework\w*|Postgres\w*)\b|\b\w+\.\w+\.\w+|\b\d{2}[0-9A-Z]\d{2}:|\bat \w+\.|\n|[0-9a-f]{32}")]
    private static partial Regex Details();
}
