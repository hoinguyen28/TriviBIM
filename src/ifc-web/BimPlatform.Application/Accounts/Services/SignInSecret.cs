using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace BimPlatform.Application.Accounts.Services;

/// <summary>The random value that a session cookie or an add-in token carries.</summary>
public static class SignInSecret
{
    private const int Bytes = 32;

    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(Bytes));

    // A plain hash is enough: the value is random and long, so it cannot be guessed like a password.
    public static byte[] HashOf(string secret) => SHA256.HashData(Encoding.UTF8.GetBytes(secret));
}
