namespace BimPlatform.Application.Common.Interfaces;

/// <summary>Who sent the request. Only for requests that need a sign-in.</summary>
public interface ICurrentUserService
{
    Guid AccountId { get; }

    /// <summary>The web session or token the request came with.</summary>
    Guid SignInId { get; }

    /// <summary>An administrator in a web session. An add-in token never gives administrator rights.</summary>
    bool IsAdministrator { get; }
}
