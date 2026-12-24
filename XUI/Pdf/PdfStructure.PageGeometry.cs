using System.IO.Compression;

namespace XUI.Pdf;

internal sealed partial class PdfStructure
{
    private sealed record PageGeometry(double X0, double Y0, double W, double H, int Rotate);
}
