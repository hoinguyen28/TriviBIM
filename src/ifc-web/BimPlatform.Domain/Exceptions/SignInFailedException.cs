namespace BimPlatform.Domain.Exceptions;

/// <summary>One message for every reason, so that the answer does not show whether the account exists.</summary>
public class SignInFailedException : DomainException
{
    public SignInFailedException() : base("Sign-in failed.") { }
}
