namespace BimPlatform.Domain.Exceptions;

/// <summary>A version cannot be read, now or later. The message is for the user; the inner exception has the details.</summary>
public class VersionParseException(string message, Exception? cause = null) : Exception(message, cause);
