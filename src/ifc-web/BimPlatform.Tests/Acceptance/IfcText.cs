using System.Text;

namespace BimPlatform.Tests.Acceptance;

/// <summary>Small IFC files made in memory. Every file is different from all others.</summary>
internal static class IfcText
{
    public static string Text(string schema = "IFC4", string data = "") =>
        $"""
        ISO-10303-21;
        HEADER;
        FILE_DESCRIPTION(('{Guid.NewGuid()}'),'2;1');
        FILE_NAME('','2026-01-01T00:00:00',(''),(''),'','','');
        FILE_SCHEMA(('{schema}'));
        ENDSEC;
        DATA;
        {data}
        ENDSEC;
        END-ISO-10303-21;
        """.ReplaceLineEndings("\n");

    /// <summary>A model without elements.</summary>
    public static byte[] Small() => Encoding.ASCII.GetBytes(Text());

    /// <summary>Accepted by the upload, but no reader knows this schema, so the version becomes Failed.</summary>
    public static byte[] Unreadable() => Encoding.ASCII.GetBytes(Text("IFC9"));

    /// <summary>All walls have the same name, as many elements of one type have in real models.</summary>
    public static byte[] WithWalls(int count) => Encoding.ASCII.GetBytes(Text(data: string.Join("\n",
        Enumerable.Range(1, count).Select(i => $"#{i}=IFCWALL('{i:D22}',$,'Basic Wall',$,$,$,$,$,$);"))));

    /// <summary>A model without elements of exactly this size, filled with spaces in the middle.</summary>
    public static byte[] OfSize(int size)
    {
        var (start, end) = Halves();
        var content = new byte[size];
        content.AsSpan().Fill((byte)' ');
        start.CopyTo(content, 0);
        end.CopyTo(content, size - end.Length);
        return content;
    }

    /// <summary>What stands before and after the data section of a model without elements.</summary>
    public static (byte[] Start, byte[] End) Halves()
    {
        var text = Text(data: "|");
        var middle = text.LastIndexOf('|');
        return (Encoding.ASCII.GetBytes(text[..middle]), Encoding.ASCII.GetBytes(text[(middle + 1)..]));
    }
}
