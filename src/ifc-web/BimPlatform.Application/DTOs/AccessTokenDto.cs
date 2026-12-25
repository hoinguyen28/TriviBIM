namespace BimPlatform.Application.DTOs;

public record AccessTokenDto(Guid TokenId, string DeviceName, DateTime CreatedAt, DateTime ExpiresAt);
