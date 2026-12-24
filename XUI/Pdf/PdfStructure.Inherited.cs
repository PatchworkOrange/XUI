using System.IO.Compression;

namespace XUI.Pdf;

internal sealed partial class PdfStructure
{
    private sealed record Inherited(string FT, long Ff, object? V, object? DV, string DA, long Q, object? Opt, long MaxLen);
}
