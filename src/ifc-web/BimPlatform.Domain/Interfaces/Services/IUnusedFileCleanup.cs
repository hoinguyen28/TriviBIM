namespace BimPlatform.Domain.Interfaces.Services;

public interface IUnusedFileCleanup
{
    /// <summary>Asks the background work to delete released files now. Does not wait for it.</summary>
    void Request();

    /// <summary>
    /// Has a reserved file released and deleted, unless a version uses it by then. Goes on trying while the database
    /// or the storage is away.
    /// </summary>
    void GiveUp(string storagePath);
}
