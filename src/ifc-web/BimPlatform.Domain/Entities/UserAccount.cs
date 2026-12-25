using BimPlatform.Domain.Common;

namespace BimPlatform.Domain.Entities;

public class UserAccount : BaseEntity
{
    public const int FailuresBeforeLock = 5;
    public static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(15);

    public string Username { get; private set; } = default!;

    /// <summary>Unique key. User names are ASCII only, so upper case has no culture or Unicode surprises.</summary>
    public string NormalizedUsername { get; private set; } = default!;

    public string DisplayName { get; private set; } = default!;
    public string PasswordHash { get; private set; } = default!;
    public bool IsAdmin { get; private set; }
    public bool IsDisabled { get; private set; }
    public int FailedSignIns { get; private set; }
    public DateTime? LockedUntil { get; private set; }

    private UserAccount() { }

    public UserAccount(string username, string displayName, string passwordHash, bool isAdmin, DateTimeOffset now)
    {
        Username = username;
        NormalizedUsername = Normalize(username);
        DisplayName = displayName;
        PasswordHash = passwordHash;
        IsAdmin = isAdmin;
        CreatedAt = now.UtcDateTime;
    }

    public static string Normalize(string username) => username.ToUpperInvariant();

    public bool CanSignIn(DateTimeOffset now) => !IsDisabled && (LockedUntil is null || LockedUntil <= now.UtcDateTime);

    public void Update(string displayName, bool isAdmin, bool isDisabled)
    {
        DisplayName = displayName;
        IsAdmin = isAdmin;
        IsDisabled = isDisabled;
    }
}
