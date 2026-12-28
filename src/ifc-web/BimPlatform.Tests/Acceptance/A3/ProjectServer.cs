using System.Net;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>A running server with the accounts of the access matrix. Costly parts are made when a test first asks for them.</summary>
public sealed class ProjectServer : IAsyncLifetime
{
    private readonly Lazy<Task<ProjectCast>> _cast;
    private readonly Lazy<Task<ProjectIds>> _house;
    private readonly Lazy<Task<ApiCaller>> _root;

    public ProjectServer()
    {
        _cast = new(() => ProjectCast.CreateAsync(Accounts));
        _house = new(async () => await (await CastAsync()).CreateProjectAsync(parsed: true));
        _root = new(() => Accounts.SignInAsRootAsync());
    }

    public AccountServer Accounts { get; } = new();
    public TestApp App => Accounts.App;

    public Task<ProjectCast> CastAsync() => _cast.Value;

    /// <summary>A project of the cast with a parsed model. Only for requests that must not change anything.</summary>
    public Task<ProjectIds> HouseAsync() => _house.Value;

    /// <summary>A new account with a web session.</summary>
    public async Task<(Account Account, ApiCaller Session)> NewUserAsync(bool isAdmin = false)
    {
        var account = await AccountServer.CreateAccountAsync(await _root.Value, isAdmin);
        return (account, await Accounts.SignInAsync(account));
    }

    /// <summary>A project whose only member is the caller as manager. The caller needs no administrator right.</summary>
    public async Task<Guid> CreateProjectAsync(ApiCaller manager, string name = "Project", string description = "")
    {
        var username = (await manager.MeAsync()).Expect(HttpStatusCode.OK, "setup: who is the manager").Json.GetProperty("username").GetString()!;
        return await (await _root.Value).CreateProjectForAsync(username, name, description);
    }

    /// <summary>An empty model in a new project of the cast, used by the manager's session.</summary>
    public async Task<ModelClient> NewModelAsync()
    {
        var manager = (await CastAsync()).ManagerSession;
        return await ModelClient.CreateAsync(manager, await CreateProjectAsync(manager));
    }

    public async Task<ApiCaller> TokenOfAsync(Account account) =>
        Accounts.WithToken((await Accounts.IssueTokenAsync(account)).Token);

    public Task InitializeAsync() => Accounts.InitializeAsync();

    public Task DisposeAsync() => Accounts.DisposeAsync();
}
