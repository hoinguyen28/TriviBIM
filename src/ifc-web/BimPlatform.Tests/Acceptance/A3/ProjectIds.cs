namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>The ids that can stand in an address below a project.</summary>
public sealed record ProjectIds(Guid ProjectId, Guid UserId, Guid ModelId, Guid VersionId, Guid ElementId)
{
    public static ProjectIds Unknown() => new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

    public string Fill(string path) => path
        .Replace("{projectId}", ProjectId.ToString())
        .Replace("{userId}", UserId.ToString())
        .Replace("{modelId}", ModelId.ToString())
        .Replace("{versionId}", VersionId.ToString())
        .Replace("{elementId}", ElementId.ToString());

    /// <summary>What a client can compare: status, content type and body, with each of these ids replaced by its name.</summary>
    public string Mask(ApiResponse response)
    {
        var text = $"{(int)response.Status} {response.ContentType}\n{response.BodyWithoutTraceId}";
        foreach (var (name, id) in new[]
                 {
                     ("<project>", ProjectId), ("<user>", UserId), ("<model>", ModelId), ("<version>", VersionId),
                     ("<element>", ElementId),
                 })
        foreach (var format in new[] { "D", "N" })
            text = text.Replace(id.ToString(format), name, StringComparison.OrdinalIgnoreCase);
        return text;
    }
}
