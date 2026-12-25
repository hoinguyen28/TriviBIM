using BimPlatform.Application.Accounts.Services;
using BimPlatform.Application.DTOs;
using BimPlatform.Domain.Entities;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.CreateAccessToken;

public class CreateAccessTokenCommandHandler(SignInIssuer issuer) : IRequestHandler<CreateAccessTokenCommand, IssuedAccessTokenDto>
{
    public async Task<IssuedAccessTokenDto> Handle(CreateAccessTokenCommand request, CancellationToken ct)
    {
        var deviceName = request.DeviceName!.Trim();
        var issued = await issuer.IssueAsync(request.Username!, request.Password!,
            (userId, hash, now) => SignIn.ForAddIn(userId, hash, deviceName, now), ct);
        return new IssuedAccessTokenDto(issued.Secret, issued.SignIn.Id, issued.SignIn.ExpiresAt, UserProfileDto.From(issued.User));
    }
}
