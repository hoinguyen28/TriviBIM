using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Accounts.Queries.GetProfile;

public record GetProfileQuery : IRequest<UserProfileDto>;
