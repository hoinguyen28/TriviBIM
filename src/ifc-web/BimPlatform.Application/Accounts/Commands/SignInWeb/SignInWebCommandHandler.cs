using BimPlatform.Application.Accounts.Services;
using BimPlatform.Domain.Entities;
using MediatR;

namespace BimPlatform.Application.Accounts.Commands.SignInWeb;

public class SignInWebCommandHandler(SignInIssuer issuer) : IRequestHandler<SignInWebCommand, IssuedSignIn>
{
    public Task<IssuedSignIn> Handle(SignInWebCommand request, CancellationToken ct)
        => issuer.IssueAsync(request.Username!, request.Password!, SignIn.ForWeb, ct);
}
