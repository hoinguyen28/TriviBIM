using BimPlatform.Domain.Entities;

namespace BimPlatform.Domain.Interfaces.Repositories;

public interface IParseJobRepository
{
    /// <summary>Takes the oldest upload and marks its version as being read. Null when nothing waits.</summary>
    Task<ParseJob?> TakeNextAsync(Guid runId, CancellationToken ct = default);

    /// <summary>Ends the job. Does nothing when the version was deleted.</summary>
    Task CompleteAsync(Guid versionId, CancellationToken ct = default);

    /// <summary>Ends the job. Does nothing when the version was deleted.</summary>
    Task FailAsync(Guid versionId, string message, CancellationToken ct = default);

    /// <summary>Gives back what the run has begun and not ended, as if it had not begun it. For the normal stop.</summary>
    Task ReleaseAsync(Guid runId, CancellationToken ct = default);
}
