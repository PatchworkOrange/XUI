using System.Diagnostics;

namespace XUI.Pdf;

public partial class XPdfViewer
{
    private enum EditKind
    {
        None,
        Field,
        Note,
        FreeText
    }
}
