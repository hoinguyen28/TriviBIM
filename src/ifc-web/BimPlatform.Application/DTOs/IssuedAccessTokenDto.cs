namespace BimPlatform.Application.DTOs;

/// <summary>The only answer that contains the token text.</summary>
public record IssuedAccessTokenDto(string Token, Guid TokenId, DateTime ExpiresAt, UserProfileDto User);
