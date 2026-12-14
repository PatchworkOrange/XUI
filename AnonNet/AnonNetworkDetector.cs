using System.Diagnostics;
using System.Net.Sockets;

namespace XUI.AnonNet;

/// <summary>
/// Detects installed/running anonymous-network software: loopback port probes,
/// process checks, managed-folder and well-known install locations, and PATH.
/// </summary>
public static class AnonNetworkDetector
{
    public static async Task<NetworkProbeResult> CheckAsync(
        AnonNetworkDefinition def,
        string managedRoot,
        CancellationToken ct = default)
    {
        if (def.Kind == AnonNetworkKind.NativeProtocol || def.Id == "clearnet")
        {
            return new NetworkProbeResult(def, true, true, false, null,
                def.Kind == AnonNetworkKind.NativeProtocol
                    ? "Built into OmniNet — nothing to install"
                    : "Direct connection — always available");
        }

        var notes = new List<string>();

        int? listeningPort = null;
        foreach (int port in def.ProbePorts)
        {
            if (await IsListeningAsync(port, ct).ConfigureAwait(false))
            {
                listeningPort = port;
                break;
            }
        }

        if (listeningPort != null)
        {
            notes.Add($"127.0.0.1:{listeningPort} is listening");
        }

        string? runningProcess = null;
        foreach (string name in def.ProcessNames)
        {
            var processes = Process.GetProcessesByName(name);
            try
            {
                if (processes.Length > 0)
                {
                    runningProcess = name + ".exe";
                    break;
                }
            }
            finally
            {
                foreach (var p in processes)
                {
                    p.Dispose();
                }
            }
        }

        if (runningProcess != null)
        {
            notes.Add($"{runningProcess} is running");
        }

        string? installPath = FindInstallPath(def, managedRoot);
        if (installPath != null)
        {
            notes.Add($"found at {installPath}");
        }

        bool running = listeningPort != null || runningProcess != null;
        bool installed = installPath != null || running;
        string detail = notes.Count > 0
            ? string.Join("; ", notes)
            : "not detected — Setup will download the official build";
        if (installPath != null && !running)
        {
            detail += " (installed, not running)";
        }

        return new NetworkProbeResult(def, installed, running, listeningPort != null, installPath, detail);
    }

    public static async Task<IReadOnlyList<NetworkProbeResult>> CheckAllAsync(
        string managedRoot,
        CancellationToken ct = default)
    {
        var results = new List<NetworkProbeResult>();
        foreach (var def in AnonNetworkCatalog.All)
        {
            results.Add(await CheckAsync(def, managedRoot, ct).ConfigureAwait(false));
        }

        return results;
    }

    private static async Task<bool> IsListeningAsync(int port, CancellationToken ct)
    {
        try
        {
            using var client = new TcpClient();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromMilliseconds(400));
            await client.ConnectAsync("127.0.0.1", port, timeout.Token).ConfigureAwait(false);
            return client.Connected;
        }
        catch (Exception ex) when (ex is SocketException or OperationCanceledException
                                   or InvalidOperationException or IOException)
        {
            return false;
        }
    }

    private static string? FindInstallPath(AnonNetworkDefinition def, string managedRoot)
    {
        // 1) Managed folder (downloaded/extracted by OmniNet setup).
        string managed = Path.Combine(managedRoot, def.Id);
        if (Directory.Exists(managed) && Directory.EnumerateFileSystemEntries(managed).Any())
        {
            return managed;
        }

        string managedDownloads = Path.Combine(managed, "downloads");
        if (Directory.Exists(managedDownloads) && Directory.EnumerateFileSystemEntries(managedDownloads).Any())
        {
            return managedDownloads;
        }

        // 2) Well-known install locations.
        var roots = new[]
        {
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            Environment.GetFolderPath(Environment.SpecialFolder.Desktop),
        };
        foreach (string root in roots)
        {
            if (root.Length == 0)
            {
                continue;
            }

            foreach (string dirName in def.InstallDirNames)
            {
                string candidate = Path.Combine(root, dirName);
                if (Directory.Exists(candidate))
                {
                    return candidate;
                }
            }
        }

        // 3) On PATH (first preferred executable name).
        if (def.ExeNames.Length > 0)
        {
            string? pathEnv = Environment.GetEnvironmentVariable("PATH");
            if (!string.IsNullOrEmpty(pathEnv))
            {
                foreach (string dir in pathEnv.Split(Path.PathSeparator))
                {
                    string trimmed = dir.Trim().Trim('"');
                    if (trimmed.Length == 0)
                    {
                        continue;
                    }

                    foreach (string exe in def.ExeNames)
                    {
                        string candidate = Path.Combine(trimmed, exe);
                        if (File.Exists(candidate))
                        {
                            return candidate;
                        }
                    }
                }
            }
        }

        return null;
    }
}
