using System.Diagnostics;

namespace XUI.PE;

public static partial class PeDumper
{
    private sealed class HandleWrapper(IntPtr handle) : IDisposable
    {
        public IntPtr Value { get; } = handle;

        public void Dispose()
        {
            if (handle != IntPtr.Zero)
            {
                CloseHandle(handle);
            }
        }
    }
}
