namespace BimPlatform.Application.Common.Exceptions;

/// <summary>The request ended or broke before the upload was complete.</summary>
public class IncompleteUploadException(Exception inner) : Exception("The upload is not complete.", inner);
