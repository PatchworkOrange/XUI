using System.Runtime.InteropServices;

namespace XUI.Editors;

public partial class XRichTextEditor
{
    [StructLayout(LayoutKind.Sequential)]
    private struct TABLECELLPARMS
    {
        public int dxWidth;
        public ushort flags;
        public ushort wShading;
        public short dxBrdrLeft;
        public short dyBrdrTop;
        public short dxBrdrRight;
        public short dyBrdrBottom;
        public int crBrdrLeft;
        public int crBrdrTop;
        public int crBrdrRight;
        public int crBrdrBottom;
        public int crBackPat;
        public int crForePat;
    }
}
