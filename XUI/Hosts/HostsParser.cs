using System.Net;
using System.Text.RegularExpressions;

namespace XUI.Hosts;

/// <summary>
/// Parses/renders hosts-file text losslessly (comments, blank lines, disabled
/// entries and unrecognized lines are preserved), validates IPs/hostnames, and
/// detects duplicate hostnames across enabled entries.
/// </summary>
public static partial class HostsParser
{
    public static List<HostsLine> Parse(string text)
    {
        var lines = new List<HostsLine>();
        if (string.IsNullOrEmpty(text))
        {
            return lines;
        }

        string normalized = text.Replace("\r\n", "\n").Replace('\r', '\n');
        string[] parts = normalized.Split('\n');
        int count = parts.Length;
        if (parts[count - 1].Length == 0)
        {
            count--; // trailing newline
        }

        for (int i = 0; i < count; i++)
        {
            lines.Add(ParseLine(parts[i]));
        }

        return lines;
    }

    public static string Render(IEnumerable<HostsLine> lines)
    {
        var list = lines.ToList();
        if (list.Count == 0)
        {
            return "";
        }

        return string.Join("\r\n", list.Select(l => l.Render())) + "\r\n";
    }

    private static HostsLine ParseLine(string raw)
    {
        string trimmed = raw.Trim();
        if (trimmed.Length == 0)
        {
            return new HostsLine
            {
                Kind = HostsLineKind.Blank,
                Raw = raw
            };
        }

        if (trimmed.StartsWith('#'))
        {
            string rest = trimmed[1..].Trim();
            if (TryParseEntry(rest, out string ip, out List<string> hosts, out string comment))
            {
                return new HostsLine
                {
                    Kind = HostsLineKind.DisabledEntry,
                    Raw = raw,
                    Ip = ip,
                    Hosts = hosts,
                    Comment = comment,
                };
            }

            return new HostsLine
            {
                Kind = HostsLineKind.Comment,
                Raw = raw
            };
        }

        if (TryParseEntry(trimmed, out string eIp, out List<string> eHosts, out string eComment))
        {
            return new HostsLine
            {
                Kind = HostsLineKind.Entry,
                Raw = raw,
                Ip = eIp,
                Hosts = eHosts,
                Comment = eComment,
            };
        }

        return new HostsLine
        {
            Kind = HostsLineKind.Comment,
            Raw = raw
        };
    }

    private static bool TryParseEntry(string text, out string ip, out List<string> hosts, out string comment)
    {
        ip = "";
        hosts = [];
        comment = "";
        string body = text;
        int hash = text.IndexOf('#');
        if (hash >= 0)
        {
            body = text[..hash];
            comment = text[(hash + 1)..].Trim();
        }

        string[] tokens = body.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (tokens.Length < 2)
        {
            return false;
        }

        if (!IPAddress.TryParse(tokens[0], out _))
        {
            return false;
        }

        ip = tokens[0];
        hosts = tokens[1..].ToList();
        return hosts.Count > 0;
    }

    // ---------------------------------------------------------------- validation

    public static bool IsValidIp(string text) => IPAddress.TryParse(text?.Trim(), out _);

    [GeneratedRegex("^(?=.{1,253}$)([a-zA-Z0-9_](?:[a-zA-Z0-9_-]{0,61}[a-zA-Z0-9_])?)(\\.[a-zA-Z0-9_](?:[a-zA-Z0-9_-]{0,61}[a-zA-Z0-9_])?)*$")]
    private static partial Regex HostnameRegex();

    public static bool IsValidHostname(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        string t = text.Trim().TrimEnd('.');
        if (IPAddress.TryParse(t, out _))
        {
            return true; // literal IP as hostname is tolerated
        }

        return HostnameRegex().IsMatch(t);
    }

    /// <summary>
    /// Hostnames bound by more than one enabled entry (name → IPs).
    /// </summary>
    public static Dictionary<string, List<string>> FindDuplicates(IEnumerable<HostsLine> lines)
    {
        var map = new Dictionary<string, List<string>>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in lines.Where(l => l.Enabled))
        {
            foreach (string host in line.Hosts)
            {
                if (!map.TryGetValue(host, out var ips))
                {
                    map[host] = ips = [];
                }

                if (!ips.Contains(line.Ip))
                {
                    ips.Add(line.Ip);
                }
            }
        }

        return map.Where(kv => kv.Value.Count > 1)
                  .ToDictionary(kv => kv.Key, kv => kv.Value, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// All hostnames present on any entry line (enabled or disabled).
    /// </summary>
    public static HashSet<string> AllHostnames(IEnumerable<HostsLine> lines) =>
        new(lines.Where(l => l.IsEntry).SelectMany(l => l.Hosts), StringComparer.OrdinalIgnoreCase);
}
