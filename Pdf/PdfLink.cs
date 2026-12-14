namespace XUI.Pdf;

public sealed record PdfLink(RectangleF Bounds, string? Uri, int Page, float? Top);
