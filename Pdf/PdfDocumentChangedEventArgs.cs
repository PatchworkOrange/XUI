namespace XUI.Pdf;

public sealed class PdfDocumentChangedEventArgs(IReadOnlyCollection<int>? pages) : EventArgs
{
    public IReadOnlyCollection<int>? Pages { get; } = pages;
}
