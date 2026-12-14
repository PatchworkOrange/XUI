using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

namespace XUI.Forensics;

/// <summary>
/// Reads a registry key's last-write time via RegQueryInfoKey (not exposed by RegistryKey on .NET).
/// </summary>
public static partial class RegistryLastWrite
{
    public static DateTimeOffset? Get(RegistryKey key)
    {
        try
        {
            int rc = RegQueryInfoKey(key.Handle.DangerousGetHandle(), null, out _, IntPtr.Zero,
                out _, out _, out _, out _, out _, out _, IntPtr.Zero, out var ft);
            if (rc != 0)
            {
                return null;
            }

            long fileTime = ((long)ft.HighDateTime << 32) | ft.LowDateTime;
            if (fileTime <= 0)
            {
                return null;
            }

            return DateTimeOffset.FromFileTime(fileTime);
        }
        catch (Exception)
        {
            return null;
        }
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern int RegQueryInfoKey(IntPtr hKey, StringBuilder? lpClass,
        out uint lpcchClass, IntPtr lpReserved, out uint lpcSubKeys, out uint lpcbMaxSubKeyLen,
        out uint lpcbMaxClassLen, out uint lpcValues, out uint lpcbMaxValueNameLen,
        out uint lpcbMaxValueLen, IntPtr lpSecurityDescriptor, out FILETIME lpftLastWriteTime);
}
