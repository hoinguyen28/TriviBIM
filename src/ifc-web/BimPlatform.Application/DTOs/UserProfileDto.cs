using BimPlatform.Domain.Entities;

namespace BimPlatform.Application.DTOs;

public record UserProfileDto(Guid UserId, string Username, string DisplayName, bool IsAdmin)
{
    public static UserProfileDto From(UserAccount user) => new(user.Id, user.Username, user.DisplayName, user.IsAdmin);
}
