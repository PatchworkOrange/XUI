using System.ComponentModel;
using System.Runtime.InteropServices;

namespace XUI.Recovery;

/// <summary>
/// Reads a raw volume (<c>\\.\C:</c>) or a disk-image file via Win32 file I/O.
/// Opening a raw system volume requires administrator rights; failures surface as
/// <see cref="VolumeAccessException"/>.
/// </summary>
public sealed class FileVolumeReader : IVolumeReader
{
    private IntPtr _handle = IntPtr.Zero;
    private bool _disposed;

    public ulong Length
 { get; }

    public FileVolumeReader(string path)
    {
        string devicePath = Normalize(path);
        const uint GenericRead = 0x80000000;
        const uint FileShareRead = 1;
        const uint FileShareWrite = 2;
        const uint OpenExisting = 3;
        _handle = CreateFile(devicePath, GenericRead, FileShareRead | FileShareWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (_handle == new IntPtr(-1))
        {
            int err = Marshal.GetLastWin32Error();
            string hint = err == 5
                ? " Access denied — raw volume access requires running as administrator."
                : "";
            throw new VolumeAccessException($"Cannot open '{path}' (Win32 error {err}: {new Win32Exception(err).Message}).{hint}");
        }

        Length = GetFileSizeEx(_handle, out long size) && size >= 0 ? (ulong)size : ulong.MaxValue;
    }

    private static string Normalize(string path)
    {
        if (path.StartsWith("\\\\.\\", StringComparison.Ordinal))
        {
            return path;
        }

        // "C:", "C:\\", "C:\\file.img" drive-letter forms become device paths only for bare drives.
        if (path.Length == 2 && path[1] == ':')
        {
            return "\\\\.\\" + path;
        }

        if (path.Length == 3 && path[1] == ':' && path[2] == '\\')
        {
            return "\\\\.\\" + path[..2];
        }

        return path; // regular file path (disk image)
    }

    public int Read(ulong offset, byte[] buffer, int index, int count)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_handle == IntPtr.Zero || count <= 0)
        {
            return 0;
        }

        if (!SetFilePointerEx(_handle, checked((long)offset), out _, 0))
        {
            return 0;
        }

        // ReadFile always fills from the start of the array, so stage through a scratch chunk.
        var scratch = new byte[Math.Min(count, 65536)];
        int total = 0;
        while (total < count)
        {
            int want = Math.Min(scratch.Length, count - total);
            if (!ReadFile(_handle, scratch, want, out int read, IntPtr.Zero) || read <= 0)
            {
                break;
            }

            Array.Copy(scratch, 0, buffer, index + total, read);
            total += read;
        }

        return total;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        if (_handle != IntPtr.Zero && _handle != new IntPtr(-1))
        {
            CloseHandle(_handle);
            _handle = IntPtr.Zero;
        }
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFile(string fileName, uint desiredAccess, uint shareMode,
        IntPtr securityAttributes, uint creationDisposition, uint flagsAndAttributes, IntPtr templateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadFile(IntPtr file, byte[] buffer, int bytesToRead, out int bytesRead, IntPtr overlapped);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetFilePointerEx(IntPtr file, long distanceToMove, out long newFilePointer, uint moveMethod);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFileSizeEx(IntPtr file, out long fileSize);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
