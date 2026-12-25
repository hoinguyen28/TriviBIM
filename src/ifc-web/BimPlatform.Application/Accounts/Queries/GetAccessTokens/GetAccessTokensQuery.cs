using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Accounts.Queries.GetAccessTokens;

public record GetAccessTokensQuery : IRequest<IReadOnlyList<AccessTokenDto>>;
