using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.CreateUser;

public record CreateUserCommand(string? Username, string? DisplayName, string? Password, bool? IsAdmin) : IRequest<UserAccountDto>;
