using BimPlatform.Domain.Interfaces.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;

namespace BimPlatform.Infrastructure.Services;

/// <summary>Salted PBKDF2-HMAC-SHA512 in the format of ASP.NET Core Identity.</summary>
public class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int Iterations = 210_000;
    private static readonly object NoUser = new();

    private readonly PasswordHasher<object> _hasher =
        new(Options.Create(new PasswordHasherOptions { IterationCount = Iterations }));
    private readonly string _decoy;

    public Pbkdf2PasswordHasher() => _decoy = Hash(Guid.NewGuid().ToString());

    public string Hash(string password) => _hasher.HashPassword(NoUser, password);

    public bool Verify(string? hash, string password)
        => _hasher.VerifyHashedPassword(NoUser, hash ?? _decoy, password) != PasswordVerificationResult.Failed && hash is not null;
}
