namespace BimPlatform.Application.ModelVersions.Rules;

public static class UploadedFileName
{
    /// <summary>The last part of a path. The sender may use another system, so both separators count everywhere.</summary>
    public static string WithoutPath(string name) => name[(name.LastIndexOfAny(['/', '\\']) + 1)..];
}
