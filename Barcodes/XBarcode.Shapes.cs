namespace XUI.Barcodes;

public partial class XBarcode
{
    private sealed record Shapes(
            List<Rectangle> Dark,
            List<(string Text, Rectangle Bounds)> Texts,
            Rectangle Symbol, string Error);
}
