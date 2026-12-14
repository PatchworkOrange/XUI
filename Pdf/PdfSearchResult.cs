namespace XUI.Pdf;

public sealed record PdfSearchResult(int Page, int Start, int Length, IReadOnlyList<RectangleF> Bounds);
