using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Files;

/// <summary>Rule 18: uploads that fail inside the server or come incomplete.</summary>
[Collection(A4Collection.Name)]
public sealed class FailedUploadTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A4.18"), Trait("Rule", "A4.10")]
    public async Task A4_18_Upload_that_the_database_refuses_leaves_no_file_and_uses_no_number()
    {
        var model = await server.NewModelAsync();
        var seed = await model.UploadAndReadAsync(UploadBody.Small);
        var tables = await HeldWrites.TablesWithAsync(server.App, seed.ToString());
        var database = new Database(server.App.ConnectionString);
        var files = StoredFiles.Remember(server.App);
        ApiResponse response;
        await database.QueryAsync("CREATE FUNCTION a4_refuse() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE EXCEPTION 'test'; END $$");
        try
        {
            foreach (var table in tables)
                await database.QueryAsync($"CREATE TRIGGER a4_refuse BEFORE INSERT ON {table} FOR EACH ROW EXECUTE FUNCTION a4_refuse()");
            response = await model.TryUploadAsync(UploadBody.Small);
        }
        finally
        {
            await database.QueryAsync("DROP FUNCTION a4_refuse() CASCADE");
        }

        ((int)response.Status).Should().BeGreaterThanOrEqualTo(500, "{0}", response);
        await files.ExpectNothingNewAsync("the upload failed");
        (await model.ListNumbersAsync()).Should().Equal(1);
        (await model.UploadAsync(UploadBody.Small)).GetProperty("number").GetInt32().Should().Be(2);
    }

    [Fact, Trait("Rule", "A4.18")]
    public async Task A4_18_Form_that_ends_after_the_file_without_its_last_line_is_refused()
    {
        var model = await server.NewModelAsync();
        var files = StoredFiles.Remember(server.App);
        var form = UploadBody.Small.ToHttpContent();
        var complete = await form.ReadAsByteArrayAsync();
        using var request = new HttpRequestMessage(HttpMethod.Post, model.PathOf("/versions")) { Content = new ByteArrayContent(complete[..^60]) };
        request.Content.Headers.ContentType = form.Headers.ContentType;
        request.Headers.Add("X-CSRF", "1");

        using var response = await model.Caller.Client.SendAsync(request);

        ((int)response.StatusCode).Should().BeInRange(400, 499);
        (await model.ListVersionsAsync()).Should().BeEmpty();
        await files.ExpectNothingNewAsync("the form was cut off");
    }
}
