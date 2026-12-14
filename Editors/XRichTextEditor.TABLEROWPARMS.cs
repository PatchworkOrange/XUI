using System.Runtime.InteropServices;

namespace XUI.Editors;

public partial class XRichTextEditor
{
    [StructLayout(LayoutKind.Sequential)]
    private struct TABLEROWPARMS
    {
        public byte cbRow;
        public byte cbCell;
        public byte cCell;
        public byte cRow;
        public int dxCellMargin;
        public int dxIndent;
        public int dyHeight;
        public uint bits; // nAlignment:3, fRTL:1, fKeep:1, fKeepFollow:1, fWrap:1, fIdentCells:1
        public int cpStartRow;
        public byte bTableLevel;
        public byte iCell;
    }
}
