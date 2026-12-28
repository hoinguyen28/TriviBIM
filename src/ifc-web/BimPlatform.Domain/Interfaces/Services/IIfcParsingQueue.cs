namespace BimPlatform.Domain.Interfaces.Services;

public interface IIfcParsingQueue
{
    /// <summary>Tells the background work that a new version waits in the database. Does not wait for it.</summary>
    void Notify();
}
