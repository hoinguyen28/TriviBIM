using BimPlatform.Application.DTOs;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.CreateAccessToken;

public record CreateAccessTokenCommand(string? Username, string? Password, string? DeviceName) : IRequest<IssuedAccessTokenDto>;
