using System.Text.Json;
using Xunit.Sdk;

namespace BimPlatform.Tests.Acceptance.A5;

internal static class JsonFields
{
    /// <summary>The text of a field that must be in the answer, or null.</summary>
    public static string? Text(this JsonElement json, string name) =>
        json.TryGetProperty(name, out var value) ? value.GetString() : throw new XunitException($"The answer has no field '{name}': {json}.");
}
