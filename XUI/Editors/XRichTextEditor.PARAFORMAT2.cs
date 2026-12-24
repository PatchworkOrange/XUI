using System.Runtime.InteropServices;

namespace XUI.Editors;

public partial class XRichTextEditor
{
    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct PARAFORMAT2
    {
        public int cbSize;
        public uint dwMask;
        public ushort wNumbering;
        public ushort wEffects;
        public int dxStartIndent;
        public int dxRightIndent;
        public int dxOffset;
        public ushort wAlignment;
        public short cTabCount;
        public fixed int rgxTabs[32];
        public int dySpaceBefore;
        public int dySpaceAfter;
        public int dyLineSpacing;
        public short sStyle;
        public byte bLineSpacingRule;
        public byte bOutlineLevel;
        public ushort wShadingWeight;
        public ushort wShadingStyle;
        public ushort wNumberingStart;
        public ushort wNumberingStyle;
        public ushort wNumberingTab;
        public ushort wBorderSpace;
        public ushort wBorderWidth;
        public ushort wBorders;
    }
}
