namespace BimPlatform.API.Requests;

public record UpdateUserRequest(string? DisplayName, bool? IsAdmin, bool? IsDisabled);
