using System.CodeDom.Compiler;

namespace XUI.Native;

internal static partial class NativeMethods
{
    public struct SCROLLBARINFO
    {
        public int cbSize;

        public RECT rcScrollBar;

        public int dxyLineButton;

        public int xyThumbTop;

        public int xyThumbBottom;

        public int reserved;

        public int state0;

        public int state1;

        public int state2;

        public int state3;

        public int state4;

        public int state5;
    }
}
