using System.Net;
using System.Text;
using BimPlatform.Tests.Acceptance.A3;
using BimPlatform.Tests.Acceptance.A4.Running;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>
/// Rule 19 at the moment when the server writes the properties it has read. It writes them in another order than the
/// deletion takes the elements, so each of the two can wait for the other.
/// </summary>
[Collection(A4Collection.Name)]
public sealed class ReviewDeletionWhileStoringTests(ProjectServer server)
{
    private const int Walls = 400;

    [Theory, Trait("Rule", "A4.19")]
    [InlineData(DeletionScope.Version)]
    [InlineData(DeletionScope.Model)]
    [InlineData(DeletionScope.Project)]
    public async Task A4_19_Deletion_while_the_properties_are_stored(DeletionScope scope)
    {
        var database = new Database(server.App.ConnectionString);
        var files = StoredFiles.Remember(server.App);
        var model = await server.NewModelAsync();
        var set = "Set " + Guid.NewGuid().ToString("N");
        ApiResponse deletion;
        await using (var waits = await LockWaits.HoldAsync(server.App.ConnectionString))
        {
            await StopAtSecondPropertyAsync(database, set);
            try
            {
                var versionId = (await model.UploadAsync(UploadBody.Of(WallsWithProperties(set)))).GetProperty("id").GetGuid();
                (await waits.WaitForAsync(1, TimeSpan.FromSeconds(20))).Should().BeTrue("setup: the server is about to store the second property");

                var deleting = model.Caller.DeleteAsync(scope.PathOf(model, versionId));
                await waits.WaitForAsync(2, TimeSpan.FromSeconds(3));
                await waits.ReleaseAsync();
                deletion = await deleting;
            }
            finally
            {
                await waits.ReleaseAsync();
                // One at a time: the reading of a version may still be at work on both tables.
                await database.QueryAsync("DROP FUNCTION a4_stop() CASCADE");
                await database.QueryAsync("DROP FUNCTION a4_patient() CASCADE");
                await database.QueryAsync("DROP SEQUENCE a4_stop_count");
            }
        }

        deletion.Expect(HttpStatusCode.NoContent, $"deleting the {scope} works at any time");
        await files.ExpectNothingNewAsync("everything was deleted");
    }

    // PostgreSQL ends the transaction that looks for a deadlock first, by default the one that has waited for a second:
    // the deletion. The times only keep that so on a slow machine.
    private static async Task StopAtSecondPropertyAsync(Database database, string set)
    {
        await database.QueryAsync(
            $"""
            CREATE SEQUENCE a4_stop_count;
            CREATE FUNCTION a4_stop() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
              IF NEW."SetName" = '{set}' AND nextval('a4_stop_count') = 2 THEN
                PERFORM set_config('deadlock_timeout', '30s', true);
                {LockWaits.WaitHere}
              END IF;
              RETURN NEW;
            END $$;
            CREATE FUNCTION a4_patient() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN
              PERFORM set_config('deadlock_timeout', '5s', true);
              RETURN OLD;
            END $$;
            """);
        await database.QueryAsync("""CREATE TRIGGER a4_stop BEFORE INSERT ON "PropertySets" FOR EACH ROW EXECUTE FUNCTION a4_stop()""");
        await database.QueryAsync("""CREATE TRIGGER a4_patient BEFORE DELETE ON "IfcElements" FOR EACH ROW EXECUTE FUNCTION a4_patient()""");
    }

    private static byte[] WallsWithProperties(string set) => Encoding.ASCII.GetBytes(IfcText.Text(data: string.Join("\n",
        Enumerable.Range(0, Walls).Select(i =>
            $"""
            #{4 * i + 1}=IFCWALL('{3 * i:D22}',$,'Wall',$,$,$,$,$,$);
            #{4 * i + 2}=IFCPROPERTYSINGLEVALUE('Name',$,IFCLABEL('x'),$);
            #{4 * i + 3}=IFCPROPERTYSET('{3 * i + 1:D22}',$,'{set}',$,(#{4 * i + 2}));
            #{4 * i + 4}=IFCRELDEFINESBYPROPERTIES('{3 * i + 2:D22}',$,$,$,(#{4 * i + 1}),#{4 * i + 3});
            """))));
}
