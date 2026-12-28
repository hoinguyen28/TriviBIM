namespace BimPlatform.Domain.Entities;

/// <summary>
/// A version that waits to be read or is being read. It is written in the transaction of the upload and goes in the one
/// that ends the reading, so a stop or crash at any moment loses no version.
/// </summary>
public class ParseJob
{
    public Guid VersionId { get; private set; }

    /// <summary>Given by the database in the order of the uploads.</summary>
    public long Position { get; private set; }

    /// <summary>
    /// How many runs of the server have begun to read the version and did not stop in the normal way. Another try in
    /// the same run does not count, so an outage of the database or the storage does not use tries up.
    /// </summary>
    public int Runs { get; private set; }

    /// <summary>The run that began to read the version last.</summary>
    public Guid? RunId { get; private set; }

    private ParseJob() { }

    public ParseJob(Guid versionId) => VersionId = versionId;

    public void BeginIn(Guid runId)
    {
        if (RunId == runId) return;
        RunId = runId;
        Runs++;
    }
}
