using System.Net;
using BimPlatform.Tests.Support;
using FluentAssertions;
using Npgsql;

namespace BimPlatform.Tests.Acceptance.A3;

/// <summary>Requests that meet a deletion. The second request passes the project check before the deletion is finished.</summary>
[Collection(A3Collection.Name)]
public sealed class ReviewDeletionRaceTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A3.4"), Trait("Rule", "A3.11")]
    [InlineData("DELETE", "")]
    [InlineData("PUT", "")]
    [InlineData("POST", "/ifc-files")]
    [InlineData("POST", "/members")]
    [InlineData("PUT", "/members/{userId}")]
    [InlineData("DELETE", "/members/{userId}")]
    public async Task A3_11_Request_during_the_deletion_of_the_project_is_no_server_error(string method, string tail)
    {
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        var path = AccessMatrix.Project + tail;
        var body = SampleBodies.For(AccessMatrix.Find(method, path), cast.Spare.Username).Valid;

        var (deleted, second) = await DuringAsync("ProjectMembers",
            () => cast.ManagerSession.DeleteAsync(ProjectCalls.PathOf(project.ProjectId)),
            () => cast.ManagerSession.SendAnyAsync(method, project.Fill(path), body));

        deleted.Expect(HttpStatusCode.NoContent, "delete the project");
        second.Expect(HttpStatusCode.NotFound, "the project is gone");
    }

    [Fact, Trait("Rule", "A3.16")]
    public async Task A3_16_Deleting_a_file_twice_at_once_is_no_server_error()
    {
        var cast = await server.CastAsync();
        var project = await cast.CreateProjectAsync();
        Task<ApiResponse> Delete() => cast.ManagerSession.DeleteAsync(project.Fill(AccessMatrix.Project + "/ifc-files/{fileId}"));

        var (first, second) = await DuringAsync("IfcFiles", Delete, Delete);

        new[] { first, second }.Should().Contain(r => r.Status == HttpStatusCode.NoContent)
            .And.OnlyContain(r => r.Status == HttpStatusCode.NoContent || r.Status == HttpStatusCode.NotFound, "{0} | {1}", first, second);
    }

    /// <summary>Rows of the table can be read but not written until both requests wait, the first one in front.</summary>
    private async Task<(ApiResponse First, ApiResponse Second)> DuringAsync(
        string table, Func<Task<ApiResponse>> first, Func<Task<ApiResponse>> second)
    {
        await using var connection = new NpgsqlConnection(server.App.ConnectionString);
        await connection.OpenAsync();
        await using var transaction = await connection.BeginTransactionAsync();
        await using (var hold = new NpgsqlCommand($"LOCK TABLE \"{table}\" IN SHARE MODE", connection, transaction))
            await hold.ExecuteNonQueryAsync();
        var running = first();
        await WaitForAsync(server.App, 1);
        var late = second();
        await WaitForAsync(server.App, 2);
        await transaction.CommitAsync();
        return (await running, await late);
    }

    private static async Task WaitForAsync(TestApp app, int count)
    {
        var database = new Database(app.ConnectionString);
        for (var i = 0; i < 250; i++)
        {
            var waiting = await database.QueryAsync(
                "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'");
            if (int.Parse(waiting[0]) >= count) return;
            await Task.Delay(20);
        }
        throw new TimeoutException($"Setup: {count} requests should wait for the database.");
    }
}
