namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>One account for each column of the access matrix, signed in every way the column allows.</summary>
public sealed class ProjectCast
{
    private readonly Dictionary<Who, List<(string Name, ApiCaller Caller)>> _callers = [];

    public Account Manager { get; private init; } = null!;
    public Account Checker { get; private init; } = null!;
    public Account Engineer { get; private init; } = null!;
    public Account Viewer { get; private init; } = null!;

    /// <summary>A further member of every project, for requests about a member.</summary>
    public Account Target { get; private init; } = null!;

    /// <summary>Never a member at the start.</summary>
    public Account Spare { get; private init; } = null!;

    public ApiCaller ManagerSession => _callers[Who.Manager][0].Caller;
    public ApiCaller AdminSession => _callers[Who.AdminSession][0].Caller;

    /// <summary>Web session and token for the members and the outsider; one caller for the other columns.</summary>
    public IReadOnlyList<(string Name, ApiCaller Caller)> this[Who who] => _callers[who];

    public IEnumerable<(Who Who, string Name, ApiCaller Caller)> Everybody =>
        _callers.SelectMany(c => c.Value.Select(v => (c.Key, v.Name, v.Caller)));

    public static async Task<ProjectCast> CreateAsync(AccountServer server)
    {
        using var root = await server.SignInAsRootAsync();
        Task<Account> New(string name) => AccountServer.CreateAccountAsync(root, username: AccountServer.NewName(name));
        var cast = new ProjectCast
        {
            Manager = await New("manager"), Checker = await New("checker"), Engineer = await New("engineer"),
            Viewer = await New("viewer"), Target = await New("target"), Spare = await New("spare"),
        };
        foreach (var (who, account) in new[]
                 {
                     (Who.Manager, cast.Manager), (Who.Checker, cast.Checker), (Who.Engineer, cast.Engineer),
                     (Who.Viewer, cast.Viewer), (Who.Outsider, await New("outsider")),
                 })
            cast._callers[who] =
            [
                ($"{who} with a session", await server.SignInAsync(account)),
                ($"{who} with a token", server.WithToken((await server.IssueTokenAsync(account)).Token)),
            ];
        cast._callers[Who.AdminSession] = [("administrator with a session", await server.SignInAsRootAsync())];
        cast._callers[Who.AdminToken] = [("administrator with a token", server.WithToken((await server.IssueTokenAsync(server.Root)).Token))];
        cast._callers[Who.Nobody] = [("nobody", server.Anonymous())];
        return cast;
    }

    /// <summary>A project with the four roles, the target as engineer and one model with one version. An element id is real only when parsed.</summary>
    public async Task<ProjectIds> CreateProjectAsync(bool parsed = false)
    {
        var projectId = await AdminSession.CreateProjectForAsync(Manager.Username);
        foreach (var (account, role) in new[] { (Checker, "checker"), (Engineer, "engineer"), (Viewer, "viewer"), (Target, "engineer") })
            await ManagerSession.AddMemberAsync(projectId, account, role);
        var model = await ModelClient.CreateAsync(ManagerSession, projectId);
        var versionId = await model.UploadAndReadAsync(parsed ? UploadBody.House : UploadBody.Small);
        var elementId = parsed ? await model.FirstElementAsync(versionId) : Guid.NewGuid();
        return new ProjectIds(projectId, Target.UserId, model.Id, versionId, elementId);
    }
}
