using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using XUI.Shredding;

namespace XUI.Unlocking;

/// <summary>
/// Force deletion pipeline: plain delete → terminate Restart-Manager lockers →
/// secure overwrite → rename-away trick → reboot-scheduled deletion.
/// </summary>
public static class ForceDeleter
{
    public static ForceDeleteResult Delete(string path, ForceDeleteOptions? options = null, Action<string>? log = null)
    {
        options ??= new ForceDeleteOptions();
        bool isDirectory = Directory.Exists(path);
        if (!isDirectory && !File.Exists(path))
        {
            return new ForceDeleteResult(ForceDeleteOutcome.Deleted, 0, 0, null); // already gone
        }

        int lockersFound = 0;
        int lockersTerminated = 0;

        void ClearReadOnly()
        {
            try
            {
                var attrs = File.GetAttributes(path);
                if (attrs.HasFlag(FileAttributes.ReadOnly))
                {
                    File.SetAttributes(path, attrs & ~FileAttributes.ReadOnly);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
            }
        }

        bool TryPlainDelete()
        {
            try
            {
                ClearReadOnly();
                if (isDirectory)
                {
                    Directory.Delete(path, recursive: true);
                }
                else
                {
                    File.Delete(path);
                }

                return true;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log?.Invoke($"Plain delete failed for {path}: {ex.Message}");
                return false;
            }
        }

        if (TryPlainDelete())
        {
            return new ForceDeleteResult(ForceDeleteOutcome.Deleted, 0, 0, null);
        }

        var lockers = RestartManager.QueryLockers(path);
        if (lockers.Count == 0)
        {
            lockers = FileLockerFinder.FindLockers(path);
        }

        lockersFound = lockers.Count;
        foreach (var locker in lockers)
        {
            log?.Invoke($"Locked by PID {locker.Pid} ({locker.Name}, {locker.AppTypeName})");
        }

        if (options.TerminateLockers && lockers.Count > 0)
        {
            foreach (var locker in lockers)
            {
                try
                {
                    using var proc = Process.GetProcessById(locker.Pid);
                    proc.Kill(entireProcessTree: false);
                    lockersTerminated++;
                    log?.Invoke($"Terminated PID {locker.Pid} ({locker.Name})");
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or ArgumentException)
                {
                    log?.Invoke($"Cannot terminate PID {locker.Pid}: {ex.Message}");
                }
            }

            if (TryPlainDelete())
            {
                return new ForceDeleteResult(ForceDeleteOutcome.Deleted, lockersFound, lockersTerminated, null);
            }
        }

        if (options.ShredBeforeDelete && !isDirectory)
        {
            try
            {
                var shredOptions = options.Shred ?? ShredOptions.NistClear;
                // Shred without its own delete so a failure still falls through cleanly below.
                var keepOptions = new ShredOptions
                {
                    Passes = shredOptions.Passes,
                    PatternForPass = shredOptions.PatternForPass,
                    Verify = shredOptions.Verify,
                    RenameBeforeDelete = false,
                    DeleteAfter = false,
                    ChunkSize = shredOptions.ChunkSize,
                };
                FileShredder.ShredFile(path, keepOptions);
                log?.Invoke($"Securely overwrote {Path.GetFileName(path)} ({keepOptions.Passes} pass(es))");
                if (TryPlainDelete())
                {
                    return new ForceDeleteResult(ForceDeleteOutcome.Deleted, lockersFound, lockersTerminated, null);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log?.Invoke($"Secure overwrite failed for {path}: {ex.Message}");
            }
        }

        // Rename-away trick: renaming a locked file often succeeds where delete fails.
        string tempName = Path.Combine(
            Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".",
            "~unlock" + Guid.NewGuid().ToString("N") + ".tmp");
        try
        {
            if (isDirectory)
            {
                Directory.Move(path, tempName);
            }
            else
            {
                File.Move(path, tempName);
            }

            log?.Invoke($"Renamed locked item aside to {Path.GetFileName(tempName)}");
            try
            {
                if (isDirectory)
                {
                    Directory.Delete(tempName, recursive: true);
                }
                else
                {
                    File.Delete(tempName);
                }

                return new ForceDeleteResult(ForceDeleteOutcome.Deleted, lockersFound, lockersTerminated, null);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Temp copy is still locked; schedule its deletion below via the temp path.
                path = tempName;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log?.Invoke($"Rename-aside failed: {ex.Message}");
        }

        if (options.ScheduleRebootDelete && ScheduleDeleteAtReboot(path))
        {
            log?.Invoke($"Scheduled for deletion at next reboot: {path}");
            return new ForceDeleteResult(ForceDeleteOutcome.ScheduledForReboot, lockersFound, lockersTerminated, null);
        }

        return new ForceDeleteResult(ForceDeleteOutcome.Failed, lockersFound, lockersTerminated,
            "File is locked and could not be removed (close the locking application or run as administrator).");
    }

    private static bool ScheduleDeleteAtReboot(string path)
    {
        const uint MovefileDelayUntilReboot = 0x00000004;
        return MoveFileEx(path, null, MovefileDelayUntilReboot);
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool MoveFileEx(string existingFileName, string? newFileName, uint flags);
}
