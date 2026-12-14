using System.Runtime.InteropServices;

namespace XUI.Processes;

/// <summary>
/// Enumerates system handles via NtQuerySystemInformation(SystemHandleInformation).
/// Type names are resolved by duplicating one handle of each type per process and
/// querying its OBJECT_TYPE_INFORMATION (cached per process id + type number).
/// </summary>
public static class SystemHandleEnumerator
{
    private const int SystemHandleInformation = 16;
    private const int ObjectTypeInformation = 2;
    private const uint ProcessDupHandle = 0x0040;
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint DuplicateSameAccess = 0x00000002;

    /// <summary>
    /// Enumerates handles, optionally filtered to one process. Returns an empty list
    /// when the query fails (typically insufficient privilege for other processes;
    /// the current process's handles are always enumeratable).
    /// </summary>
    public static List<SystemHandleInfo> Enumerate(int? processId = null)
    {
        var results = new List<SystemHandleInfo>();
        IntPtr buffer = IntPtr.Zero;
        try
        {
            int infoBytes = 0;
            int size = 0x10000;
            while (true)
            {
                buffer = Marshal.AllocHGlobal(size);
                int status = NtQuerySystemInformation(SystemHandleInformation, buffer, size, out int returned);
                if (status == 0)
                {
                    infoBytes = returned;
                    break;
                }

                // STATUS_INFO_LENGTH_MISMATCH = 0xC0000004
                Marshal.FreeHGlobal(buffer);
                buffer = IntPtr.Zero;
                if (status != unchecked((int)0xC0000004) || size >= 256 * 1024 * 1024)
                {
                    return results;
                }

                size = Math.Max(size * 2, returned);
            }

            long count = Marshal.ReadIntPtr(buffer).ToInt64();
            if (count <= 0)
            {
                return results;
            }

            // Self-calibrate the entry stride from the returned byte count: layouts
            // differ (24-byte packed entries on current Windows vs 32-byte aligned).
            int entrySize = Math.Max(16, (infoBytes - IntPtr.Size) / (int)count);
            int offset = IntPtr.Size;
            // Field offsets. Packed x64 layout (24B): ProcessId ULONG@0, TypeNumber@4,
            // Flags@5, Handle@6, Object@8, GrantedAccess@16. Aligned x64 (32B) uses
            // ULONG_PTR ProcessId@0, Type@8, Handle@10, Object@16, Access@24.
            bool x64 = IntPtr.Size == 8;
            bool aligned = x64 && entrySize >= 32;
            int pidSize = aligned ? 8 : 4;
            int typeOff = pidSize;
            int handleOff = typeOff + 2;
            int objectOff = x64 ? (aligned ? 16 : 8) : 8;
            int accessOff = x64 ? (aligned ? 24 : 16) : 12;
            long limit = buffer.ToInt64() + infoBytes;

            var wanted = new List<(int Pid, ushort Handle, byte TypeNum, uint Access, ulong ObjAddr)>();
            for (long i = 0; i < count; i++)
            {
                long o = buffer.ToInt64() + offset + i * entrySize;
                if (o + entrySize > limit)
                {
                    break;
                }

                long pid = pidSize == 8
                    ? Marshal.ReadIntPtr(new IntPtr(o)).ToInt64()
                    : Marshal.ReadInt32(new IntPtr(o));
                if (processId.HasValue && pid != processId.Value)
                {
                    continue;
                }

                byte typeNum = Marshal.ReadByte(new IntPtr(o + typeOff));
                ushort handle = (ushort)Marshal.ReadInt16(new IntPtr(o + handleOff));
                ulong objAddr = x64
                    ? (ulong)Marshal.ReadIntPtr(new IntPtr(o + objectOff)).ToInt64()
                    : (uint)Marshal.ReadInt32(new IntPtr(o + objectOff));
                uint access = (uint)Marshal.ReadInt32(new IntPtr(o + accessOff));
                wanted.Add(((int)pid, handle, typeNum, access, objAddr));
            }

            var typeNames = ResolveTypeNames(wanted);
            foreach (var w in wanted)
            {
                string typeName = typeNames.TryGetValue((w.Pid, w.TypeNum), out var n) ? n : $"Type {w.TypeNum}";
                results.Add(new SystemHandleInfo(w.Pid, w.Handle, w.TypeNum, typeName, w.Access, w.ObjAddr));
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // ntdll unavailable — return whatever we have (empty).
        }
        finally
        {
            if (buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        return results;
    }

    private static Dictionary<(int Pid, byte Type), string> ResolveTypeNames(
        List<(int Pid, ushort Handle, byte TypeNum, uint Access, ulong ObjAddr)> wanted)
    {
        var names = new Dictionary<(int, byte), string>();
        int currentPid = Environment.ProcessId;
        // Only the current process's handles are duplicated for type-name resolution:
        // duplicating arbitrary handles across all processes is slow and can fault on
        // exotic kernel object types. Other processes report raw type numbers.
        foreach (var group in wanted.GroupBy(w => w.Pid).Where(g => g.Key == currentPid))
        {
            IntPtr processHandle = OpenProcess(ProcessDupHandle | ProcessQueryLimitedInformation, false, group.Key);
            if (processHandle == IntPtr.Zero)
            {
                continue;
            }

            try
            {
                var seenTypes = new HashSet<byte>();
                foreach (var w in group)
                {
                    if (!seenTypes.Add(w.TypeNum))
                    {
                        continue;
                    }

                    string? typeName = QueryDuplicatedTypeName(processHandle, w.Handle);
                    if (typeName != null)
                    {
                        names[(group.Key, w.TypeNum)] = typeName;
                    }
                }
            }
            finally
            {
                CloseHandle(processHandle);
            }
        }

        return names;
    }

    private static string? QueryDuplicatedTypeName(IntPtr processHandle, ushort handleValue)
    {
        if (!DuplicateHandle(GetCurrentProcess(), new IntPtr(handleValue), GetCurrentProcess(),
                out IntPtr dup, 0, false, DuplicateSameAccess))
        {
            // Cross-process: duplicate from the source process handle.
            if (!DuplicateHandle(processHandle, new IntPtr(handleValue), GetCurrentProcess(),
                    out dup, 0, false, DuplicateSameAccess))
            {
                return null;
            }
        }

        IntPtr buffer = Marshal.AllocHGlobal(1024);
        try
        {
            // OBJECT_TYPE_INFORMATION: UNICODE_STRING TypeName at offset 0; its Buffer
            // points to the string data inside this same allocation.
            int status = NtQueryObject(dup, ObjectTypeInformation, buffer, 1024, out _);
            if (status != 0)
            {
                return null;
            }

            int len = Marshal.ReadInt16(buffer);
            IntPtr strPtr = Marshal.ReadIntPtr(buffer, IntPtr.Size);
            long offset = strPtr.ToInt64() - buffer.ToInt64();
            if (len <= 0 || offset < 0 || offset + len > 1024)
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

    [DllImport("ntdll.dll")]
    private static extern int NtQuerySystemInformation(int infoClass, IntPtr infoBuffer, int infoBufferSize, out int returnLength);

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
