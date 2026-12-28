namespace BimPlatform.Domain.Interfaces.Services;

public interface IUnusedFileCleanup
{
    /// <summary>Asks the background work to delete released files now. Does not wait for it.</summary>
    void Request();
}
