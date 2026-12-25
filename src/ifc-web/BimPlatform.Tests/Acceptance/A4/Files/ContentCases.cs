using System.IO.Compression;
using System.Text;
using BimPlatform.Tests.Support;

namespace BimPlatform.Tests.Acceptance.A4.Files;

/// <summary>Files for rule 15, by a name that says what is special.</summary>
internal static class ContentCases
{
    private const string End = "END-ISO-10303-21;";
    private const string OtherSchema = "AUTOMOTIVE_DESIGN";
    private static readonly byte[] ByteOrderMark = [0xEF, 0xBB, 0xBF];

    public static readonly IReadOnlyDictionary<string, Func<byte[]>> Accepted = new Dictionary<string, Func<byte[]>>
    {
        ["IFC2X3"] = () => Bytes(IfcText.Text("IFC2X3")),
        ["IFC4X3_ADD2"] = () => Bytes(IfcText.Text("IFC4X3_ADD2")),
        ["byte order mark"] = () => [.. ByteOrderMark, .. IfcText.Small()],
        ["byte order mark and white space"] = () => [.. ByteOrderMark, .. Bytes("\r\n \t"), .. IfcText.Small()],
        ["white space in front"] = () => Bytes("\r\n\t  " + IfcText.Text()),
        ["lower case"] = () => Bytes(IfcText.Text().ToLowerInvariant()),
        ["lower-case schema only"] = () => Bytes(IfcText.Text("ifc4")),
        ["Windows line ends"] = () => Bytes(IfcText.Text().ReplaceLineEndings("\r\n") + "\r\n"),
        ["no line ends"] = () => Bytes(IfcText.Text().ReplaceLineEndings("")),
        ["white space in the schema entry"] = () => Bytes(IfcText.Text().Replace("FILE_SCHEMA(('IFC4'))", "FILE_SCHEMA\n ( (\t'IFC4' )\n)")),
        ["much white space at the end"] = () => Bytes(IfcText.Text() + string.Concat(Enumerable.Repeat(" \t\r\n", 5_000))),
        ["long header"] = () => Bytes(IfcText.Text().Replace("FILE_DESCRIPTION(('", $"FILE_DESCRIPTION(('{new string('d', 100_000)}','")),
        ["other schema named in the data"] = () => Bytes(IfcText.Text(data: $"/* FILE_SCHEMA(('{OtherSchema}')); */")),
    };

    public static readonly IReadOnlyDictionary<string, Func<byte[]>> Refused = new Dictionary<string, Func<byte[]>>
    {
        ["empty"] = () => [],
        ["white space only"] = () => Bytes(" \r\n"),
        ["byte order mark only"] = () => ByteOrderMark,
        ["a text"] = () => Bytes("This is not a model.\n"),
        ["a zip with a model"] = Zip,
        ["zeros"] = () => new byte[2000],
        ["UTF-16"] = () => [.. Encoding.Unicode.GetPreamble(), .. Encoding.Unicode.GetBytes(IfcText.Text())],
        ["text before the start"] = () => Bytes("x" + IfcText.Text()),
        ["start word without the semicolon"] = () => Bytes(IfcText.Text().Replace("ISO-10303-21;\nHEADER", "ISO-10303-21\nHEADER")),
        ["another standard"] = () => Bytes(IfcText.Text().Replace("ISO-10303-21;", "ISO-10303-28;")),
        ["another schema"] = () => Bytes(IfcText.Text(OtherSchema)),
        ["IFC inside the schema name"] = () => Bytes(IfcText.Text("MYIFC4")),
        ["no schema entry"] = () => Bytes(WithoutSchema()),
        ["IFC schema only in the data"] = () => Bytes(IfcText.Text(OtherSchema, "/* FILE_SCHEMA(('IFC4')); */")),
        ["schema entry only in the data"] = () => Bytes(WithoutSchema().Replace("DATA;", "DATA;\nFILE_SCHEMA(('IFC4'));")),
        ["IFC only in the description"] = () => Bytes(IfcText.Text(OtherSchema).Replace("FILE_DESCRIPTION(('", "FILE_DESCRIPTION(('IFC4 ")),
        ["schema entry inside a text of the header"] = () =>
            Bytes(IfcText.Text(OtherSchema).Replace("FILE_NAME('',", "FILE_NAME('FILE_SCHEMA((''IFC4''));',")),
        ["house cut off at the end word"] = () => CutHouse(End.Length),
        ["house cut off by one character"] = () => CutHouse(1),
        ["house cut in half"] = () => CutHouse(100_000),
        ["header only"] = () => Bytes(IfcText.Text().Split("DATA;")[0]),
        ["text after the end"] = () => Bytes(IfcText.Text() + "\nmore"),
        ["end word only in the data"] = () => Bytes(IfcText.Text(data: $"/* {End} */").TrimEnd()[..^End.Length]),
    };

    private static string WithoutSchema() => IfcText.Text().Replace("FILE_SCHEMA(('IFC4'));\n", "");

    private static byte[] CutHouse(int missing) => Bytes(File.ReadAllText(Fixtures.HouseV1).TrimEnd())[..^missing];

    private static byte[] Zip()
    {
        using var stream = new MemoryStream();
        using (var zip = new ZipArchive(stream, ZipArchiveMode.Create))
        using (var entry = zip.CreateEntry("model.ifc", CompressionLevel.NoCompression).Open())
            entry.Write(IfcText.Small());
        return stream.ToArray();
    }

    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);
}
