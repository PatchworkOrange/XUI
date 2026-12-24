namespace XUI.Pdf;

public sealed record PdfOutlineItem(string Title, int Page, float? Top, IReadOnlyList<PdfOutlineItem> Children);
