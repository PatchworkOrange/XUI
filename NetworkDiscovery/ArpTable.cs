using System.Diagnostics;
using System.Text.RegularExpressions;

namespace XUI.NetworkDiscovery;

/// <summary>
/// Reads the local ARP cache (MAC ↔ IP) by parsing `arp -a` output.
/// </summary>
public static partial class ArpTable
{
    [GeneratedRegex(@"(\d{1,3}(?:\.\d{1,3}){3})\s+([0-9a-fA-F]{2}(?:-[0-9a-fA-F]{2}){5})")]
    private static partial Regex ArpLineRegex();

    /// <summary>
    /// Parses `arp -a` text into an IP → MAC (lowercase, colon-separated) map.
    /// </summary>
    public static Dictionary<string, string> Parse(string arpOutput)
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Match m in ArpLineRegex().Matches(arpOutput ?? ""))
        {
            string ip = m.Groups[1].Value;
            string mac = m.Groups[2].Value.Replace('-', ':').ToLowerInvariant();
            map[ip] = mac;
        }

        return map;
    }

    /// <summary>
    /// Runs the system `arp -a` and parses its output.
    /// </summary>
    public static async Task<Dictionary<string, string>> LoadAsync()
    {
        string arpExe = Path.Combine(Environment.SystemDirectory, "arp.exe");
        var psi = new ProcessStartInfo(arpExe, "-a")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };
        using var proc = Process.Start(psi)!;
        string output = await proc.StandardOutput.ReadToEndAsync().ConfigureAwait(false);
        await proc.WaitForExitAsync().ConfigureAwait(false);
        return Parse(output);
    }
}
