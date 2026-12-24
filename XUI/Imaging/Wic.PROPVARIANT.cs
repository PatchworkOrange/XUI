using System.Runtime.InteropServices;

namespace XUI.Imaging;

internal static unsafe partial class Wic
{
    [StructLayout(LayoutKind.Sequential)]
    private struct PROPVARIANT
    {
        public ushort vt;
        public ushort r1;
        public ushort r2;
        public ushort r3;
        public nint p1;
        public nint p2;
    }
}
