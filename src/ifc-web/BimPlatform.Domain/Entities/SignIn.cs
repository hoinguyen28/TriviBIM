using BimPlatform.Domain.Common;
using BimPlatform.Domain.Enums;

namespace BimPlatform.Domain.Entities;

/// <summary>A web session or an add-in token. Only a hash of its secret is kept, so a copy of the database signs nobody in.</summary>
public class SignIn : BaseEntity
{
    public static readonly TimeSpan WebIdleLimit = TimeSpan.FromHours(12);
    public static readonly TimeSpan AddInLifetime = TimeSpan.FromDays(90);

    /// <summary>A session is written back at most once in this time, not on every request.</summary>
    private static readonly TimeSpan ExtensionStep = TimeSpan.FromMinutes(1);

    public Guid UserId { get; private set; }
    public UserAccount User { get; private set; } = default!;
    public SignInKind Kind { get; private set; }
    public byte[] SecretHash { get; private set; } = default!;
    public string? DeviceName { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    private SignIn() { }

    public static SignIn ForWeb(Guid userId, byte[] secretHash, DateTimeOffset now)
        => new(userId, SignInKind.Web, secretHash, null, now, WebIdleLimit);

    public static SignIn ForAddIn(Guid userId, byte[] secretHash, string deviceName, DateTimeOffset now)
        => new(userId, SignInKind.AddIn, secretHash, deviceName, now, AddInLifetime);

    private SignIn(Guid userId, SignInKind kind, byte[] secretHash, string? deviceName, DateTimeOffset now, TimeSpan lifetime)
    {
        UserId = userId;
        Kind = kind;
        SecretHash = secretHash;
        DeviceName = deviceName;
        CreatedAt = now.UtcDateTime;
        ExpiresAt = CreatedAt + lifetime;
    }

    /// <summary>The new end when a request at <paramref name="now"/> extends this sign-in, otherwise null.</summary>
    public DateTime? ExtendedUntil(DateTimeOffset now)
    {
        var end = now.UtcDateTime + WebIdleLimit;
        return Kind == SignInKind.Web && end - ExpiresAt >= ExtensionStep ? end : null;
    }
}
