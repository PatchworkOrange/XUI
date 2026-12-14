namespace XUI.Pdf;

public sealed record PdfFieldWidget(int Page, RectangleF Bounds, string OnState)
{
    internal PdfRef? Ref
 { get; set; }
}
