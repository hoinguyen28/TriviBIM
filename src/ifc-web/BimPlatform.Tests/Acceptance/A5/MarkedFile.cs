namespace BimPlatform.Tests.Acceptance.A5;

internal static class MarkedFile
{
    /// <summary>A small file with one wall that carries the mark as its name.</summary>
    public static IfcFile Of(ReadingMark mark)
    {
        var file = new IfcFile();
        file.Element(IfcFile.NewGlobalId(), name: mark.Text);
        return file;
    }
}
