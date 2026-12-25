namespace BimPlatform.Domain.Interfaces.Services;

public interface IPasswordHasher
{
    string Hash(string password);

    /// <summary>Takes the same time for a missing hash, so that response times do not show which accounts exist.</summary>
    bool Verify(string? hash, string password);
}
