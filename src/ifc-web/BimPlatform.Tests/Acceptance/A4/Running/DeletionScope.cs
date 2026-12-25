using System.Net;
using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A4.Running;

/// <summary>What is deleted while the server works with a version of it.</summary>
public enum DeletionScope
{
    Version,
    Model,
    Project,
}

internal static class DeletionScopeCalls
{
    private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(10);

    public static string PathOf(this DeletionScope scope, ModelClient model, Guid versionId) => scope switch
    {
        DeletionScope.Version => model.PathOf(versionId),
        DeletionScope.Model => model.PathOf(),
        _ => ProjectCalls.PathOf(model.ProjectId),
    };

    /// <summary>Deletes, and fails when the answer waits for the other work to end.</summary>
    public static async Task DeleteAsync(this DeletionScope scope, ModelClient model, Guid versionId = default) =>
        (await model.Caller.DeleteAsync(scope.PathOf(model, versionId)).WaitAsync(AnswerLimit))
        .Expect(HttpStatusCode.NoContent, $"deleting the {scope} works at any time");
}
