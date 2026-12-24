using System.IO.Compression;

namespace XUI.Pdf;

internal sealed partial class PdfStructure
{
    private sealed record Glyph(string Text, double Ox, double Oy, double Dx, double Dy, double Advance, double Size, RectangleF Box);
}
