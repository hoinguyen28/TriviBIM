using MediatR;

namespace BimPlatform.Application.Accounts.Commands.ResetPassword;

public record ResetPasswordCommand(Guid UserId, string? NewPassword) : IRequest;
