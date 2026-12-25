using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BimPlatform.Tests.Acceptance;

/// <summary>Looks for a secret in every value of every table, plain, encoded or inside an encoded value.</summary>
internal static class SecretScan
{
    public static async Task<List<string>> DumpAsync(string connectionString)
    {
        var database = new Database(connectionString);
        var rows = new List<string>();
        foreach (var table in await database.ApplicationTablesAsync())
        {
            var name = table[..table.LastIndexOf(' ')];
            rows.AddRange((await database.QueryAsync($"SELECT to_jsonb(t)::text FROM {name} t")).Select(row => name + " " + row));
        }
        rows.Sort(StringComparer.Ordinal);
        return rows;
    }

    public static IEnumerable<string> ValuesOf(string dumpedRow)
    {
        using var document = JsonDocument.Parse(dumpedRow[dumpedRow.IndexOf(" {", StringComparison.Ordinal)..]);
        return Flatten(document.RootElement).ToList();
    }

    /// <summary>The places that hold the secret. The secret must be ASCII.</summary>
    public static async Task<List<string>> FindAsync(string connectionString, params string[] secrets)
    {
        var needles = secrets.SelectMany(s => new[] { Encoding.UTF8.GetBytes(s), Encoding.Unicode.GetBytes(s) })
            .SelectMany(Encodings).Distinct().ToList();
        return Find(await DumpAsync(connectionString), needles);
    }

    public static async Task<List<string>> FindBytesAsync(string connectionString, params byte[][] secrets) =>
        Find(await DumpAsync(connectionString), secrets.SelectMany(Encodings).Distinct().ToList());

    /// <summary>Fast digests without salt, which are no protection for a password.</summary>
    public static byte[][] PlainDigests(string password)
    {
        var bytes = Encoding.UTF8.GetBytes(password);
        return [MD5.HashData(bytes), SHA1.HashData(bytes), SHA256.HashData(bytes), SHA384.HashData(bytes), SHA512.HashData(bytes)];
    }

    /// <summary>What a token can carry as its secret: itself, the part after an id or prefix, and their decoded bytes.</summary>
    public static byte[][] TokenSecrets(string token)
    {
        string[] parts =
        [
            token,
            token[(token.IndexOf('_') + 1)..],
            token[(token.LastIndexOf('_') + 1)..],
            token.Split('.').MaxBy(p => p.Length)!,
        ];
        return parts.Where(p => p.Length >= 20).Distinct()
            .SelectMany(p => new[] { Encoding.UTF8.GetBytes(p), Encoding.Unicode.GetBytes(p), Decode(p) })
            .OfType<byte[]>().ToArray();
    }

    private static List<string> Find(List<string> rows, List<string> needles)
    {
        RequireRows(rows);
        return rows.Where(row => ValuesOf(row).SelectMany(v => Views(v, 3))
            .Any(view => needles.Any(n => view.Contains(n, StringComparison.OrdinalIgnoreCase)))).ToList();
    }

    private static void RequireRows(List<string> rows)
    {
        if (rows.Count == 0)
            throw new Xunit.Sdk.XunitException("The database holds no rows, so the scan would prove nothing.");
    }

    private static IEnumerable<string> Encodings(byte[] secret)
    {
        yield return Encoding.Latin1.GetString(secret);
        yield return Encoding.Latin1.GetString(secret.Reverse().ToArray());
        yield return Convert.ToHexString(secret);
        // Inside a longer value the Base64 text depends on the position modulo 3; the outer characters mix with neighbours.
        for (var shift = 0; shift < 3; shift++)
        {
            var text = Convert.ToBase64String([.. new byte[shift], .. secret]).TrimEnd('=')[(shift == 0 ? 0 : shift + 1)..^1];
            yield return text;
            yield return text.Replace('+', '-').Replace('/', '_');
        }
    }

    private static IEnumerable<string> Views(string value, int depth)
    {
        yield return value;
        if (depth == 0 || Decode(value) is not { } bytes) yield break;
        foreach (var view in Views(Encoding.Latin1.GetString(bytes), depth - 1))
            yield return view;
    }

    private static byte[]? Decode(string text)
    {
        if (text.StartsWith("\\x", StringComparison.Ordinal)) text = text[2..];
        if (text.Length < 16) return null;
        if (text.Length % 2 == 0 && text.All(Uri.IsHexDigit)) return Convert.FromHexString(text);
        var base64 = text.Replace('-', '+').Replace('_', '/').TrimEnd('=');
        try
        {
            return Convert.FromBase64String(base64.PadRight((base64.Length + 3) / 4 * 4, '='));
        }
        catch (FormatException)
        {
            return null;
        }
    }

    private static IEnumerable<string> Flatten(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => Flatten(p.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Flatten),
        JsonValueKind.String => [element.GetString()!],
        JsonValueKind.Null => [],
        _ => [element.GetRawText()],
    };
}
