namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>A body that a caller with the right may send, and readable bodies that are a 422 for this caller.</summary>
internal sealed record SampleBodies(object? Valid, params object[] Wrong)
{
    public static SampleBodies For(EndpointAccess endpoint, string newMember) => (endpoint.Method, endpoint.Tail) switch
    {
        ("PUT", "") => new(new { name = "Changed", description = "Changed" },
            new { }, new { name = "", description = "x" }, new { name = "x", description = new string('x', 1001) }),
        ("POST", "/members") => new(new { username = newMember, role = "viewer" },
            new { }, new { username = newMember, role = "owner" }, new { username = AccountServer.NewName("nobody"), role = "viewer" }),
        ("PUT", "/members/{userId}") => new(new { role = "checker" }, new { }, new { role = "owner" }),
        ("POST", "/models") or ("PUT", "/models/{modelId}") => new(new { name = ModelClient.NewName() },
            new { }, new { name = " " }, new { name = new string('x', 201) }),
        ("POST", "/models/{modelId}/versions") => new(UploadBody.Small,
            UploadBody.Small with { Field = "other" }, UploadBody.Small with { FileName = "small.txt" },
            UploadBody.Small with { Content = "no model"u8.ToArray() }, UploadBody.Small with { Note = new string('x', 1001) }),
        _ => new((object?)null),
    };
}
