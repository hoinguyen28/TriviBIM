using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Accounts.Queries.GetUsers;

public record GetUsersQuery : IRequest<IReadOnlyList<UserAccountDto>>;
