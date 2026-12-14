using System.ComponentModel;

namespace XUI.Pdf;

public class PdfLinkEventArgs(PdfLink link) : CancelEventArgs
{
    public PdfLink Link { get; } = link;
}
