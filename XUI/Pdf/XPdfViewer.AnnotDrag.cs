using System.Diagnostics;

namespace XUI.Pdf;

public partial class XPdfViewer
{
    private enum AnnotDrag
    {
        None,
        Armed,
        Move,
        Resize
    }
}
