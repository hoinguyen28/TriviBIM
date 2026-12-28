namespace BimPlatform.Domain.Interfaces.Services;

public interface IOutageCheck
{
    /// <summary>True when the database could not do its work now, false when it refused the data or something else failed.</summary>
    bool IsOutage(Exception exception);
}
