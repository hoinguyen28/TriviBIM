using BimPlatform.Tests.Acceptance.A3;
using FluentAssertions;

namespace BimPlatform.Tests.Acceptance.A4.Files;

/// <summary>Rules 13 and 14. The longest name and a NUL are in <see cref="ReviewUploadTests"/>.</summary>
[Collection(A4Collection.Name)]
public sealed class FileNameTests(ProjectServer server)
{
    [Theory, Trait("Rule", "A4.13"), Trait("Rule", "A4.14")]
    [InlineData("a b  c.ifc")]
    [InlineData("quo\"te's.ifc")]
    [InlineData("Nhà ở – 家 \U0001F3E0.ifc")]
    [InlineData("100%25 a;b=c,d&e+f.ifc")]
    [InlineData("UPPER.IFC")]
    [InlineData("mixed.v2.iFc")]
    [InlineData("CON.ifc")]
    public async Task A4_13_Download_has_the_original_name_and_bytes(string name)
    {
        var body = UploadBody.Small with { RawFileName = "filename*=UTF-8''" + Uri.EscapeDataString(name) };

        await ExpectStoredAsync(body, name);
    }

    [Fact, Trait("Rule", "A4.13")]
    public async Task A4_13_Name_as_browsers_send_it()
    {
        await ExpectStoredAsync(UploadBody.Small with { RawFileName = "filename=\"Nhà 家.ifc\"" }, "Nhà 家.ifc");
    }

    [Theory, Trait("Rule", "A4.13")]
    [InlineData(@"..\..\a.ifc", "a.ifc")]
    [InlineData("../../a.ifc", "a.ifc")]
    [InlineData(@"..\../b\c.ifc", "c.ifc")]
    [InlineData(@"C:\x\a.ifc", "a.ifc")]
    [InlineData("/x/a.ifc", "a.ifc")]
    [InlineData(@"\\server\share\a.ifc", "a.ifc")]
    [InlineData(@"{root}\absolute.ifc", "absolute.ifc")]
    [InlineData("{root}/absolute.ifc", "absolute.ifc")]
    public async Task A4_13_Only_the_last_part_of_a_path_is_kept_and_nothing_is_written_outside(string path, string name)
    {
        path = path.Replace("{root}", server.App.StorageRoot);

        await ExpectStoredAsync(UploadBody.Small with { RawFileName = "filename*=UTF-8''" + Uri.EscapeDataString(path) }, name);
        await ExpectStoredAsync(UploadBody.Small with { RawFileName = $"filename=\"{path}\"" }, name);

        StoredFiles.OutsideStorage(server.App).Should().BeEmpty();
    }

    [Theory, Trait("Rule", "A4.14"), Trait("Rule", "A4.18")]
    [InlineData("a.txt")]
    [InlineData("a.ifc.txt")]
    [InlineData("a.ifczip")]
    [InlineData("aifc")]
    [InlineData(@"a.ifc\b.txt")]
    public async Task A4_14_Other_extension_is_a_field_error_and_stores_nothing(string name)
    {
        var model = await server.NewModelAsync();
        var files = StoredFiles.Remember(server.App);

        (await model.TryUploadAsync(UploadBody.Small with { RawFileName = "filename*=UTF-8''" + Uri.EscapeDataString(name) }))
            .ExpectFieldError("file", name);

        (await model.ListVersionsAsync()).Should().BeEmpty();
        await files.ExpectNothingNewAsync("refused");
    }

    private async Task ExpectStoredAsync(UploadBody body, string name)
    {
        var model = await server.NewModelAsync();

        var version = await model.UploadAsync(body);

        version.GetProperty("fileName").GetString().Should().Be(name);
        var file = await model.DownloadAsync(version.GetProperty("id").GetGuid());
        file.Name.Should().Be(name);
        file.Has(body.Content).Should().BeTrue();
    }
}
