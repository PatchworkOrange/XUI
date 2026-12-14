using System.Runtime.InteropServices;

namespace XUI.Unlocking;

public static partial class RestartManager
{
    [StructLayout(LayoutKind.Sequential)]
    private struct RmUniqueProcess
    {
        public int dwProcessId;
        public long ProcessStartTime; // FILETIME as two DWORDs
    }
}
