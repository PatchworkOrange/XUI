using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace XUI.PE;

/// <summary>
/// Running-process PE dumper: reads the main module image out of another
/// process (full memory image, rebuilt file image, or an arbitrary region).
/// Missing/unreadable pages are zero-filled. Requires suitable privileges
/// (same-user processes normally work; elevated/system processes may not).
/// </summary>
public static partial class PeDumper
{
    private const uint ProcessVmRead = 0x0010;
    private const uint ProcessQueryInformation = 0x0400;
    private const long MaxImageSize = 512L * 1024 * 1024;
    private const long MaxRegionSize = 256L * 1024 * 1024;

    /// <summary>
    /// Whole in-memory image (SizeOfImage bytes) of the process's main module.
    /// </summary>
    public static byte[] DumpFullImage(int pid)
    {
        using var process = Process.GetProcessById(pid);
        ulong baseAddress = (ulong)process.MainModule!.BaseAddress;
        using var handle = OpenProcessHandle(pid);
        uint size = ReadSizeOfImage(handle.Value, baseAddress);
        if (size == 0 || size > MaxImageSize)
        {
            throw new InvalidOperationException($"Implausible SizeOfImage 0x{size:X} for PID {pid}.");
        }

        return ReadMemory(handle.Value, baseAddress, size);
    }

    /// <summary>
    /// Memory image rebuilt into a file-aligned layout (see <see cref="PeRebuilder.RebuildDump"/>).
    /// </summary>
    public static byte[] DumpRebuiltImage(int pid) => PeRebuilder.RebuildDump(DumpFullImage(pid));

    /// <summary>
    /// Arbitrary virtual-address region of the process.
    /// </summary>
    public static byte[] DumpRegion(int pid, ulong address, long size)
    {
        if (size <= 0 || size > MaxRegionSize)
        {
            throw new ArgumentOutOfRangeException(nameof(size), "Region size must be between 1 byte and 256 MB.");
        }

        using var handle = OpenProcessHandle(pid);
        return ReadMemory(handle.Value, address, size);
    }

    private static uint ReadSizeOfImage(IntPtr handle, ulong baseAddress)
    {
        byte[] header = ReadMemory(handle, baseAddress, 4096);
        if (header.Length < 0x40 || header[0] != (byte)'M' || header[1] != (byte)'Z')
        {
            throw new InvalidOperationException("Main module does not start with an MZ header.");
        }

        int elfanew = BitConverter.ToInt32(header, 0x3C);
        int opt = elfanew + 4 + 20;
        if (elfanew < 0 || opt + 60 > header.Length)
        {
            throw new InvalidOperationException("Corrupt PE headers in the target process.");
        }

        return BitConverter.ToUInt32(header, opt + 56);
    }

    private static byte[] ReadMemory(IntPtr handle, ulong address, long size)
    {
        var buffer = new byte[size];
        var scratch = new byte[4096];
        long offset = 0;
        while (offset < size)
        {
            int chunk = (int)Math.Min(4096, size - offset);
            IntPtr target = (IntPtr)(address + (ulong)offset);
            if (!ReadProcessMemory(handle, target, scratch, (UIntPtr)chunk, out UIntPtr read)
                || read == UIntPtr.Zero)
            {
                // Unreadable page: leave zeros and move on.
                offset += chunk;
                continue;
            }

            Array.Copy(scratch, 0, buffer, offset, (long)read);
            // Advance past the whole attempted chunk (a short read's tail stays zeroed).
            offset += chunk;
        }

        return buffer;
    }

    private static HandleWrapper OpenProcessHandle(int pid)
    {
        IntPtr handle = OpenProcess(ProcessVmRead | ProcessQueryInformation, false, pid);
        if (handle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(),
                $"Cannot open process {pid} for reading (access denied?).");
        }

        return new HandleWrapper(handle);
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, [MarshalAs(UnmanagedType.Bool)] bool inherit, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ReadProcessMemory(IntPtr process, IntPtr baseAddress,
        byte[] buffer, UIntPtr size, out UIntPtr bytesRead);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
