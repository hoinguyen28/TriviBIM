using System.Net;
using System.Text.Json;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Support;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A5.Survival;

/// <summary>Rules 2, 4, 7 and 9 for versions from before A5.</summary>
public sealed class OldVersionTests
{
    [Fact, Trait("Rule", "A5.2"), Trait("Rule", "A5.4"), Trait("Rule", "A5.7"), Trait("Rule", "A5.9"), Trait("Rule", "A5.12")]
    public async Task A5_2_Versions_of_the_server_before_are_read_when_they_were_not_and_stay_when_they_were()
    {
        await using var app = await TestApp.CreateAsync();
        var old = new OldVersions(app);
        await old.CreateDatabaseAsync();
        var walls = Enumerable.Range(0, 3).Select(_ => IfcFile.NewGlobalId()).ToArray();
        var file = new IfcFile();
        foreach (var globalId in walls)
            file.Set(file.Element(globalId, tag: "7"), "Set", file.Property("Name", "IFCLABEL('new')"));
        var content = file.Body.Content;

        var uploaded = await old.AddAsync("Uploaded", content);
        var half = await old.AddAsync("Parsing", content);
        await old.AddContentAsync(half, walls[1]);
        var unreadable = await old.AddAsync("Parsing", IfcText.Unreadable());
        var failed = await old.AddAsync("Failed", content, @"Npgsql.PostgresException: 22001 at C:\server\files\old\3.ifc");
        var failedElement = await old.AddContentAsync(failed, walls[0]);
        var parsed = await old.AddAsync("Parsed", content);
        var parsedElement = await old.AddContentAsync(parsed, walls[2]);

        await AccountServer.CreateAdminAsync(app, AccountServer.RootName, AccountServer.RootPassword);
        app.Start();
        using var caller = await SignInAsync(app);

        foreach (var id in new[] { uploaded, half })
        {
            (await ModelOf(id).WaitForEndAsync(id)).GetProperty("status").GetString().Should().Be("Parsed");
            var read = new VersionContent(ModelOf(id), id);
            (await read.ListAsync()).Select(e => e.GetProperty("globalId").GetString()).Should().BeEquivalentTo(walls);
            (await read.InfoAsync()).GetProperty("elementCount").GetInt32().Should().Be(3);
            foreach (var globalId in walls)
                (await read.PropertiesAsync(globalId)).Should().Equal(new ReadProperty("Set", "Name", "new", null, "string"));
        }
        ServerMessage.Of(await ModelOf(unreadable).WaitForEndAsync(unreadable), app);

        ServerMessage.Of(await ModelOf(failed).ReadVersionAsync(failed), app);
        (await ElementAsync(failedElement)).ExpectProblem(HttpStatusCode.NotFound, "its version failed");
        var stays = (await ElementAsync(parsedElement)).Expect(HttpStatusCode.OK, "it was read by the server before").Json;
        stays.GetProperty("name").GetString().Should().Be("Old");
        stays.Text("tag").Should().BeNull();
        stays.Text("longName").Should().BeNull();

        ModelClient ModelOf(Guid id) => new(caller, old.ProjectId, id);
        Task<ApiResponse> ElementAsync(Guid id) => caller.GetAsync(ProjectCalls.PathOf(old.ProjectId, $"/elements/{id}"));
    }

    private static async Task<ApiCaller> SignInAsync(TestApp app)
    {
        var caller = new ApiCaller(app.CreateClient());
        (await caller.PostAsync("/api/v1/auth/login", new { username = AccountServer.RootName, password = AccountServer.RootPassword }))
            .Expect(HttpStatusCode.OK, "setup: sign in");
        return caller;
    }
}
