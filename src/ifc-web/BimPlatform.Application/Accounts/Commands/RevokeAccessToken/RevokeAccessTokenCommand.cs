using MediatR;

namespace BimPlatform.Application.Accounts.Commands.RevokeAccessToken;

public record RevokeAccessTokenCommand(Guid TokenId) : IRequest;
