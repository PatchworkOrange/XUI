namespace XUI.Pdf;

internal sealed record PdfName(string Value)
{
    public override string ToString()
    {
        return "/" + Value;
    }
}
