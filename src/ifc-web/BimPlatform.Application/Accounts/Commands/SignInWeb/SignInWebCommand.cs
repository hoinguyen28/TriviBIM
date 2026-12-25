using BimPlatform.Application.Accounts.Services;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.SignInWeb;

public record SignInWebCommand(string? Username, string? Password) : IRequest<IssuedSignIn>;
