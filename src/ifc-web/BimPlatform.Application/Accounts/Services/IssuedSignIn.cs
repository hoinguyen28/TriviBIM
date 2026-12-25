using BimPlatform.Domain.Entities;

namespace BimPlatform.Application.Accounts.Services;

public record IssuedSignIn(string Secret, SignIn SignIn, UserAccount User);
