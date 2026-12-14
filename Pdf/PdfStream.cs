namespace XUI.Pdf;

internal sealed class PdfStream(PdfDict dict, byte[] raw)
{
    public PdfDict Dict { get; } = dict;

    public byte[] Raw { get; set; } = raw;

    public int ObjNum
 { get; set; }

    public int Gen
 { get; set; }
}
