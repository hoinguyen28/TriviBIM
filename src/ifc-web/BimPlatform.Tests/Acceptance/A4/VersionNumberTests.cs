using System.Net;
using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4;

/// <summary>Rules 10 and 17: numbers and equal content, one request after the other.</summary>
[Collection(A4Collection.Name)]
public sealed class VersionNumberTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A4.10")]
    public async Task A4_10_Numbers_grow_in_each_model_and_are_never_used_again()
    {
        var model = await server.NewModelAsync();
        var other = await ModelClient.CreateAsync(model.Caller, model.ProjectId);
        await ExpectNextAsync(model, 1);
        var second = await ExpectNextAsync(model, 2);
        var highest = await ExpectNextAsync(model, 3);
        await ExpectNextAsync(other, 1);

        await model.DeleteVersionAsync(highest);
        await model.DeleteVersionAsync(second);
        await ExpectNextAsync(model, 4);

        foreach (var version in await model.ListVersionsAsync())
            await model.DeleteVersionAsync(version.GetProperty("id").GetGuid());
        await ExpectNextAsync(model, 5);
        await ExpectNextAsync(other, 2);
    }

    [Fact, Trait("Rule", "A4.10")]
    public async Task A4_10_Refused_upload_uses_no_number()
    {
        var model = await server.NewModelAsync();
        var file = UploadBody.Small;
        await model.UploadAsync(file);

        (await model.TryUploadAsync(file)).ExpectProblem(HttpStatusCode.Conflict, "equal content");
        (await model.TryUploadAsync(UploadBody.Of([]))).ExpectFieldError("file", "empty");
        (await model.TryUploadAsync(UploadBody.Small with { FileName = "a.txt" })).ExpectFieldError("file", "name");
        (await model.TryUploadAsync(UploadBody.Small with { Note = new string('n', 1001) })).ExpectFieldError("note", "note");
        (await model.TryUploadAsync(UploadBody.Small with { Field = "other" })).ExpectFieldError("file", "no file");

        await ExpectNextAsync(model, 2);
    }

    [Fact, Trait("Rule", "A4.17")]
    public async Task A4_17_Only_the_content_of_the_highest_version_is_refused()
    {
        var model = await server.NewModelAsync();
        var (first, second) = (UploadBody.Small, UploadBody.Small);
        await model.UploadAsync(first);
        (await model.TryUploadAsync(first with { FileName = "other.ifc", Note = "other" })).ExpectProblem(HttpStatusCode.Conflict, "the same content");
        await model.UploadAsync(second);

        var back = await model.UploadAsync(first);
        back.GetProperty("number").GetInt32().Should().Be(3, "going back to an older version is fine");
        await (await ModelClient.CreateAsync(model.Caller, model.ProjectId)).UploadAsync(first);

        await model.DeleteVersionAsync(back.GetProperty("id").GetGuid());
        (await model.TryUploadAsync(second)).ExpectProblem(HttpStatusCode.Conflict, "version 2 is the highest again");
        (await model.UploadAsync(first)).GetProperty("number").GetInt32().Should().Be(4);
    }

    private static async Task<Guid> ExpectNextAsync(ModelClient model, int number)
    {
        var version = await model.UploadAsync(UploadBody.Small);
        version.GetProperty("number").GetInt32().Should().Be(number);
        return version.GetProperty("id").GetGuid();
    }
}
