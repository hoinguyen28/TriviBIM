using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.UpdateUser;

public record UpdateUserCommand(Guid UserId, string? DisplayName, bool? IsAdmin, bool? IsDisabled) : IRequest<UserAccountDto>;
