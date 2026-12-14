using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace XUI.SystemAudit;

/// <summary>
/// Collects OS/host/user/integrity facts for the audit header.
/// </summary>
public static class SystemInfoCollector
{
    public static SystemInfoSnapshot Collect()
    {
        string osCaption = ReadOsCaption();
        string integrity = IntegrityLabel();
        bool elevated = false;
        var groups = new List<string>();
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            elevated = new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
            foreach (var group in identity.Groups ?? [])
            {
                try
                {
                    var name = group.Translate(typeof(NTAccount)).Value;
                    if (!string.IsNullOrEmpty(name))
                    {
                        groups.Add(name);
                    }
                }
                catch (Exception)
                {
                }
            }
        }
        catch (Exception)
        {
        }

        DateTimeOffset? boot = null;
        try
        {
            long ticks = GetTickCount64();
            boot = DateTimeOffset.UtcNow.AddMilliseconds(-ticks);
        }
        catch (Exception)
        {
        }

        return new SystemInfoSnapshot(
            OsCaption: osCaption,
            HostName: Environment.MachineName,
            UserName: Environment.UserName,
            Domain: Environment.GetEnvironmentVariable("USERDOMAIN") ?? "",
            IntegrityLevel: integrity,
            IsElevated: elevated,
            Is64BitOs: Environment.Is64BitOperatingSystem,
            BootTime: boot,
            GroupNames: groups);
    }

    private static string ReadOsCaption()
    {
        try
        {
            using var key = Registry.LocalMachine.OpenSubKey(
                @"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            string product = key?.GetValue("ProductName") as string ?? "Windows";
            string build = key?.GetValue("CurrentBuildNumber") as string ?? "";
            string ubr = key?.GetValue("UBR")?.ToString() ?? "";
            string buildText = build.Length > 0
                ? ubr.Length > 0 ? $" (build {build}.{ubr})" : $" (build {build})"
                : "";
            return product + buildText;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return $"Windows (build {Environment.OSVersion.Version})";
        }
    }

    private static string IntegrityLabel()
    {
        string? sid = QueryIntegritySid();
        if (sid == null)
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                foreach (var group in identity.Groups ?? [])
                {
                    if (group.Value.StartsWith("S-1-16-", StringComparison.Ordinal))
                    {
                        sid = group.Value;
                    }
                }
            }
            catch (Exception)
            {
            }
        }

        return sid switch
        {
            "S-1-16-4096" => "Low",
            "S-1-16-8192" => "Medium",
            "S-1-16-12288" => "High",
            "S-1-16-16384" => "System",
            null => "Unknown",
            _ => sid,
        };
    }

    private static string? QueryIntegritySid()
    {
        const int TokenQuery = 0x0008;
        const int TokenIntegrityLevel = 25;
        IntPtr token = IntPtr.Zero;
        IntPtr buffer = IntPtr.Zero;
        try
        {
            if (!OpenProcessToken(GetCurrentProcess(), TokenQuery, out token))
            {
                return null;
            }

            GetTokenInformation(token, TokenIntegrityLevel, IntPtr.Zero, 0, out int needed);
            if (needed <= 0)
            {
                return null;
            }

            buffer = Marshal.AllocHGlobal(needed);
            if (!GetTokenInformation(token, TokenIntegrityLevel, buffer, needed, out _))
            {
                return null;
            }

            IntPtr sidPtr = Marshal.ReadIntPtr(buffer); // TOKEN_MANDATORY_LABEL.Sid
            if (sidPtr == IntPtr.Zero)
            {
                return null;
            }

            if (!ConvertSidToStringSid(sidPtr, out IntPtr stringSid) || stringSid == IntPtr.Zero)
            {
                return null;
            }

            try
            {
                return Marshal.PtrToStringUni(stringSid);
            }
            finally
            {
                LocalFree(stringSid);
            }
        }
        catch (Exception)
        {
            return null;
        }
        finally
        {
            if (buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(buffer);
            }

            if (token != IntPtr.Zero)
            {
                CloseHandle(token);
            }
        }
    }

    [DllImport("kernel32.dll")]
    private static extern long GetTickCount64();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetCurrentProcess();

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool OpenProcessToken(IntPtr processHandle, int desiredAccess, out IntPtr tokenHandle);

    [DllImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetTokenInformation(IntPtr tokenHandle, int tokenInformationClass,
        IntPtr tokenInformation, int tokenInformationLength, out int returnLength);

    [DllImport("advapi32.dll", EntryPoint = "ConvertSidToStringSidW", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool ConvertSidToStringSid(IntPtr sid, out IntPtr stringSid);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(IntPtr handle);
}
