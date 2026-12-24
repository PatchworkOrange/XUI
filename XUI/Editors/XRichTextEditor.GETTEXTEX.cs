using System.Runtime.InteropServices;

namespace XUI.Editors;

public partial class XRichTextEditor
{
    [StructLayout(LayoutKind.Sequential)]
    private struct GETTEXTEX
    {
        public int cb;
        public int flags;
        public int codepage;
        public nint lpDefaultChar;
        public nint lpUsedDefChar;
    }
}
