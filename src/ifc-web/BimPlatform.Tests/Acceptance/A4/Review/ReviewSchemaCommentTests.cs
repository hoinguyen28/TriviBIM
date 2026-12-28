using System.Net;
using System.Text;
using BimPlatform.Tests.Acceptance.A3;

namespace BimPlatform.Tests.Acceptance.A4.Review;

/// <summary>Rule 15: <c>/*/</c> opens a comment and does not close it.</summary>
[Collection(A4Collection.Name)]
public sealed class ReviewSchemaCommentTests(ProjectServer server)
{
    [Fact, Trait("Rule", "A4.15")]
    public async Task A4_15_Schema_in_a_comment_does_not_make_another_STEP_file_an_IFC_file()
    {
        var model = await server.NewModelAsync();

        (await model.TryUploadAsync(WithHeaderComment("AUTOMOTIVE_DESIGN", "/*/ FILE_SCHEMA(('IFC4')); */")))
            .ExpectFieldError("file", "the header names only AUTOMOTIVE_DESIGN");
    }

    [Fact, Trait("Rule", "A4.15")]
    public async Task A4_15_IFC_file_with_such_a_comment_is_accepted()
    {
        var model = await server.NewModelAsync();

        (await model.TryUploadAsync(WithHeaderComment("IFC4", "/*/ FILE_SCHEMA(('AUTOMOTIVE_DESIGN')); */")))
            .Expect(HttpStatusCode.Created, "the header names only IFC4");
    }

    private static UploadBody WithHeaderComment(string schema, string comment) =>
        UploadBody.Of(Encoding.ASCII.GetBytes(IfcText.Text(schema).Replace("HEADER;", "HEADER;\n" + comment)));
}
