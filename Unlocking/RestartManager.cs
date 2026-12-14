using System.Runtime.InteropServices;

namespace XUI.Unlocking;

/// <summary>
/// Windows Restart Manager queries: which processes are using the given files?
/// (rstrtmgr.dll — works for the current user's processes without elevation).
/// </summary>
public static partial class RestartManager
{
    private const int RmRebootReasonNone = 0;

    public static List<LockingProcess> QueryLockers(params string[] resources)
    {
        var result = new List<LockingProcess>();
        if (resources.Length == 0)
        {
            return result;
        }

        try
        {
            return QueryLockersCore(resources);
        }
        catch (EntryPointNotFoundException)
        {
            // Some Windows builds no longer export RmGetProcessInfo.
            return result;
        }
    }

    private static List<LockingProcess> QueryLockersCore(string[] resources)
    {
        var result = new List<LockingProcess>();

        string sessionKey = Guid.NewGuid().ToString("N");
        int status = RmStartSession(out uint handle, 0, sessionKey);
        if (status != 0)
        {
            return result;
        }

        try
        {
            status = RmRegisterResources(handle, (uint)resources.Length, resources, 0, IntPtr.Zero, 0, null);
            if (status != 0)
            {
                return result;
            }

            int processInfoCount = 0;
            status = RmGetProcessInfo(handle, out uint processInfoNeeded, ref processInfoCount, null);
            // RmGetProcessInfo writes the needed count into processInfoNeeded and
            // processInfoCount even on ERROR_MORE_DATA (234).
            int count = (int)processInfoNeeded;
            if (count <= 0)
            {
                return result;
            }

            var infos = new RmProcessInfo[count];
            int capacity = count;
            status = RmGetProcessInfo(handle, out processInfoNeeded, ref capacity, infos);
            if (status != 0)
            {
                return result;
            }

            foreach (var info in infos.Take(capacity))
            {
                result.Add(new LockingProcess(
                    info.Process.dwProcessId,
                    info.strAppName ?? "",
                    info.ApplicationType,
                    info.bRestartable));
            }

            return result;
        }
        finally
        {
            RmEndSession(handle);
        }
    }

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmStartSession(out uint pSessionHandle, int dwSessionFlags, string strSessionKey);

    [DllImport("rstrtmgr.dll")]
    private static extern int RmEndSession(uint pSessionHandle);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmRegisterResources(uint pSessionHandle, uint nFiles,
        string[]? rgsFilenames, uint nApplications, IntPtr rgApplications,
        uint nServices, string[]? rgsServiceNames);

    [DllImport("rstrtmgr.dll", CharSet = CharSet.Unicode)]
    private static extern int RmGetProcessInfo(uint pSessionHandle, out uint pnProcInfoNeeded,
        ref int pnProcInfo, [Out] RmProcessInfo[]? rgAffectedApps);
}
