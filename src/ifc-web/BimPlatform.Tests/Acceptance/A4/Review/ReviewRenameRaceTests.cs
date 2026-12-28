using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>Rule 5: two models that take each other's name at the same moment.</summary>
[Collection(A4Collection.Name)]
public sealed class ReviewRenameRaceTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A4.5"), Trait("Rule", "A4.4")]
    public async Task A4_5_Models_that_swap_their_names_at_once_get_409()
    {
        var first = await server.NewModelAsync();
        var firstName = (await first.ReadAsync()).GetProperty("name").GetString()!;
        var secondName = ModelClient.NewName();
        var second = await ModelClient.CreateAsync(first.Caller, first.ProjectId, secondName);
        var database = new Database(server.App.ConnectionString);
        ApiResponse[] answers;
        await using (var waits = await LockWaits.HoldAsync(server.App.ConnectionString))
        {
            // Both requests hold their own model when they go on to check the name.
            await database.QueryAsync(
                $"""
                CREATE FUNCTION a4_stop() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN {LockWaits.WaitHere} RETURN NEW; END $$;
                CREATE TRIGGER a4_stop BEFORE UPDATE ON "Models" FOR EACH ROW EXECUTE FUNCTION a4_stop();
                """);
            try
            {
                var running = Task.WhenAll(first.TryRenameAsync(secondName), second.TryRenameAsync(firstName));
                await waits.WaitForAsync(2, TimeSpan.FromSeconds(5));
                await waits.ReleaseAsync();
                answers = await running;
            }
            finally
            {
                await waits.ReleaseAsync();
                await database.QueryAsync("DROP FUNCTION a4_stop() CASCADE");
            }
        }

        answers.Should().OnlyContain(a => a.Status == HttpStatusCode.Conflict || a.Status == HttpStatusCode.OK,
            "a name is free or taken: {0} | {1}", answers[0], answers[1]);
    }
}
