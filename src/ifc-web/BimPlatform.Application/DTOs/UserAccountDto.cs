using BimPlatform.Domain.Entities;

namespace BimPlatform.Application.DTOs;

public record UserAccountDto(Guid UserId, string Username, string DisplayName, bool IsAdmin, bool IsDisabled)
{
    public static UserAccountDto From(UserAccount user)
        => new(user.Id, user.Username, user.DisplayName, user.IsAdmin, user.IsDisabled);
}
