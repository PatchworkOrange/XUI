using System.Runtime.InteropServices;
using System.Text;
using XUI.Processes;

namespace XUI.Unlocking;

/// <summary>
/// Finds processes holding a file open by scanning the system handle table:
/// File-type handles are duplicated and their object names resolved
/// (NtQueryObject), then NT device paths are translated to drive letters.
/// Works on current Windows where RmGetProcessInfo may be unavailable.
/// </summary>
public static class FileLockerFinder
{
    private const uint ProcessDupHandle = 0x0040;
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint DuplicateSameAccess = 0x00000002;
    private const int ObjectNameInformation = 1;

    /// <summary>
    /// Scans for processes holding <paramref name="path"/> open.
    /// Own process is checked first; the scan stops at <paramref name="timeout"/>
    /// (or immediately when found if <paramref name="stopWhenFound"/> is set).
    /// </summary>
    public static List<LockingProcess> FindLockers(
        string path, TimeSpan? timeout = null, bool stopWhenFound = false)
    {
        var result = new List<LockingProcess>();
        string target = Normalize(Path.GetFullPath(path));
        var deadline = DateTime.UtcNow + (timeout ?? TimeSpan.FromSeconds(30));

        var snapshot = SystemHandleEnumerator.Enumerate();
        byte? fileType = snapshot
            .FirstOrDefault(h => h.ProcessId == Environment.ProcessId && h.TypeName == "File")
            ?.ObjectTypeNumber;
        if (fileType == null)
        {
            return result;
        }

        var deviceMap = BuildDeviceMap();
        var byPid = snapshot
            .Where(h => h.ObjectTypeNumber == fileType.Value)
            .GroupBy(h => h.ProcessId)
            .OrderBy(g => g.Key == Environment.ProcessId ? 0 : 1);

        foreach (var group in byPid)
        {
            if (DateTime.UtcNow > deadline)
            {
                break;
            }

            IntPtr processHandle = OpenProcess(ProcessDupHandle | ProcessQueryLimitedInformation, false, group.Key);
            if (processHandle == IntPtr.Zero)
            {
                continue;
            }

            try
            {
                foreach (var handle in group)
                {
                    if (DateTime.UtcNow > deadline)
                    {
                        break;
                    }

                    string? objectName = QueryObjectNameWithTimeout(processHandle, handle.HandleValue);
                    if (objectName == null)
                    {
                        continue;
                    }

                    string win32Path = TranslateDevicePath(objectName, deviceMap);
                    if (string.Equals(win32Path, target, StringComparison.OrdinalIgnoreCase))
                    {
                        string appName = "";
                        try
                        {
                            using var p = System.Diagnostics.Process.GetProcessById(group.Key);
                            appName = p.ProcessName;
                        }
                        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
                        {
                        }

                        result.Add(new LockingProcess(group.Key, appName, 0, false));
                        break; // one hit per process is enough
                    }
                }
            }
            finally
            {
                CloseHandle(processHandle);
            }

            if (stopWhenFound && result.Count > 0)
            {
                break;
            }
        }

        return result;
    }

    /// <summary>
    /// NtQueryObject can block indefinitely on certain pipe handles; run it on a
    /// worker task and abandon it after a short grace period (leaked threads are
    /// reclaimed at process exit).
    /// </summary>
    private static string? QueryObjectNameWithTimeout(IntPtr sourceProcess, ushort handleValue)
    {
        var task = Task.Run(() => QueryObjectName(sourceProcess, handleValue));
        return task.Wait(TimeSpan.FromMilliseconds(250)) ? task.Result : null;
    }

    private static string Normalize(string path) => path.TrimEnd('\\');

    private static Dictionary<string, string> BuildDeviceMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (char letter = 'A'; letter <= 'Z'; letter++)
        {
            string drive = letter + ":";
            var sb = new StringBuilder(256);
            uint size = QueryDosDevice(drive, sb, (uint)sb.Capacity);
            if (size == 0)
            {
                continue;
            }

            string device = sb.ToString().TrimEnd('\0');
            if (device.Length > 0)
            {
                map[device] = drive + "\\";
            }
        }

        return map;
    }

    private static string TranslateDevicePath(string devicePath, Dictionary<string, string> deviceMap)
    {
        foreach (var (device, drive) in deviceMap.OrderByDescending(kv => kv.Key.Length))
        {
            if (devicePath.StartsWith(device, StringComparison.OrdinalIgnoreCase))
            {
                return drive + devicePath[device.Length..].TrimStart('\\');
            }
        }

        return devicePath;
    }

    private static string? QueryObjectName(IntPtr sourceProcess, ushort handleValue)
    {
        if (!DuplicateHandle(sourceProcess, new IntPtr(handleValue), GetCurrentProcess(),
                out IntPtr dup, 0, false, DuplicateSameAccess))
        {
            return null;
        }

        IntPtr buffer = Marshal.AllocHGlobal(4096);
        try
        {
            int status = NtQueryObject(dup, ObjectNameInformation, buffer, 4096, out _);
            if (status != 0)
            {
                return null;
            }

            int len = Marshal.ReadInt16(buffer);
            IntPtr strPtr = Marshal.ReadIntPtr(buffer, IntPtr.Size);
            long offset = strPtr.ToInt64() - buffer.ToInt64();
            if (len <= 0 || offset < 0 || offset + len > 4096)
            {
                return null;
            }

            return Marshal.PtrToStringUni(new IntPtr(buffer.ToInt64() + offset), len / 2);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
            CloseHandle(dup);
        }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint QueryDosDevice(string lpDeviceName, StringBuilder lpTargetPath, uint ucchMax);

    [DllImport("ntdll.dll")]
    private static extern int NtQueryObject(IntPtr handle, int infoClass, IntPtr infoBuffer, int infoBufferSize, out int returnLength);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DuplicateHandle(IntPtr sourceProcess, IntPtr sourceHandle,
        IntPtr targetProcess, out IntPtr targetHandle, uint desiredAccess, bool inheritHandle, uint options);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inherit, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GetCurrentProcess();
}
