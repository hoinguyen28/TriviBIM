using MediatR;

namespace BimPlatform.Application.Accounts.Commands.ChangePassword;

public record ChangePasswordCommand(string? CurrentPassword, string? NewPassword) : IRequest;
