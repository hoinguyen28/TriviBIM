namespace BimPlatform.Application.Common.Exceptions;

public class FileTooLargeException(long maxBytes) : Exception($"The file must not exceed {maxBytes} bytes.");
