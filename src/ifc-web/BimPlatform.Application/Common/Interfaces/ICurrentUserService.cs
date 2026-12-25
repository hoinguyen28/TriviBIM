namespace BimPlatform.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string UserId { get; }
    bool IsAuthenticated { get; }

    /// <summary>The account behind the request. Only for requests that need a sign-in.</summary>
    Guid AccountId { get; }

    /// <summary>The web session or token the request came with. Only for requests that need a sign-in.</summary>
    Guid SignInId { get; }
}
