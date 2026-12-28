namespace BimPlatform.Application.ModelVersions.Rules;

/// <summary>What the user reads when a version could not be read. The details are only in the log.</summary>
public static class ParseFailures
{
    public const string Unreadable = "The file cannot be read as an IFC file. It may be damaged or incomplete.";
    public const string Missing = "The stored file of this version is missing. Delete this version and upload the file again.";
    public const string NotOpened = "The stored file of this version cannot be opened. Please tell your administrator.";
    public const string Interrupted = "Reading this file was interrupted three times, so it was given up. Delete this version to try the file again.";
    public const string NotStored = "The content of this file could not be stored. Please tell your administrator.";
}
