using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace XUI.Forensics;

public static partial class RegistryLastWrite
{
    [StructLayout(LayoutKind.Sequential)]
    private struct FILETIME
    {
        public uint LowDateTime;
        public uint HighDateTime;
    }
}
