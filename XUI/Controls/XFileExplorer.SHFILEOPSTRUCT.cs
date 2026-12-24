using System.Runtime.InteropServices;

namespace XUI.Controls;

public partial class XFileExplorer
{
    [StructLayout(LayoutKind.Sequential)]
    private struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public nint pFrom;
        public nint pTo;
        public ushort fFlags;
        public int fAnyOperationsAborted;

        public IntPtr hNameMappings;
        public nint lpszProgressTitle;
    }

    // shellapi.h uses byte packing on 32-bit Windows.
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct SHFILEOPSTRUCT32
    {
        public IntPtr hwnd;
        public uint wFunc;
        public nint pFrom;
        public nint pTo;
        public ushort fFlags;
        public int fAnyOperationsAborted;

        public IntPtr hNameMappings;
        public nint lpszProgressTitle;
    }
}
