using System.Net.Sockets;
using System.Text;

namespace XUI.NetworkTools;

/// <summary>
/// WHOIS (RFC 3912) client: queries the registry server for a TLD, then follows
/// "Registrar WHOIS Server:" / "Whois Server:" referrals one hop to the registrar.
/// </summary>
public static class WhoisClient
{
    private static readonly Dictionary<string, string> TldServers = new(StringComparer.OrdinalIgnoreCase)
    {
        ["com"] = "whois.verisign-grs.com",
        ["net"] = "whois.verisign-grs.com",
        ["org"] = "whois.pir.org",
        ["io"] = "whois.nic.io",
        ["dev"] = "whois.nic.google",
        ["app"] = "whois.nic.google",
        ["info"] = "whois.afilias.net",
        ["biz"] = "whois.nic.biz",
        ["co"] = "whois.nic.co",
        ["me"] = "whois.nic.me",
        ["tv"] = "whois.nic.tv",
        ["cc"] = "whois.nic.cc",
        ["de"] = "whois.denic.de",
        ["uk"] = "whois.nic.uk",
        ["ru"] = "whois.tcinet.ru",
        ["cn"] = "whois.cnnic.cn",
        ["jp"] = "whois.jprs.jp",
        ["au"] = "whois.auda.org.au",
        ["br"] = "whois.registro.br",
        ["ca"] = "whois.cira.ca",
        ["fr"] = "whois.nic.fr",
        ["in"] = "whois.inregistry.net",
        ["edu"] = "whois.educause.edu",
        ["gov"] = "whois.dotgov.gov",
        ["mil"] = "whois.nic.mil",
    };

    /// <summary>
    /// Picks the default WHOIS server for a domain (IANA fallback).
    /// </summary>
    public static string ServerFor(string domain)
    {
        string tld = domain.Trim().TrimEnd('.').Split('.').LastOrDefault() ?? "";
        return TldServers.GetValueOrDefault(tld, "whois.iana.org");
    }

    /// <summary>
    /// Queries <paramref name="server"/> for <paramref name="query"/> and follows one referral hop.
    /// </summary>
    public static async Task<string> QueryAsync(
        string query, string? server = null, int port = 43, CancellationToken ct = default)
    {
        string target = server ?? ServerFor(query);
        string text = await QueryServerAsync(target, port, query, ct).ConfigureAwait(false);
        string? referral = FindReferral(text);
        if (referral != null &&
            !string.Equals(referral, target, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                string referred = await QueryServerAsync(referral, port, query, ct).ConfigureAwait(false);
                if (referred.Length > 0)
                {
                    return $"{text}\r\n\r\n----- referral: {referral} -----\r\n{referred}";
                }
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException)
            {
                // Referral is best-effort.
            }
        }

        return text;
    }

    private static string? FindReferral(string text)
    {
        foreach (string line in text.Split('\n'))
        {
            string t = line.Trim();
            foreach (string marker in new[] { "Registrar WHOIS Server:", "Whois Server:", "whois:" })
            {
                if (t.StartsWith(marker, StringComparison.OrdinalIgnoreCase))
                {
                    string candidate = t[marker.Length..].Trim();
                    if (candidate.Length > 0 && !candidate.Contains(' '))
                    {
                        return candidate;
                    }
                }
            }
        }

        return null;
    }

    private static async Task<string> QueryServerAsync(string server, int port, string query, CancellationToken ct)
    {
        using var client = new TcpClient();
        await client.ConnectAsync(server, port, ct).ConfigureAwait(false);
        await using var stream = client.GetStream();
        byte[] queryBytes = Encoding.ASCII.GetBytes(query.Trim() + "\r\n");
        await stream.WriteAsync(queryBytes, ct).ConfigureAwait(false);

        using var reader = new StreamReader(stream, Encoding.UTF8);
        var sb = new StringBuilder();
        char[] buffer = new char[8192];
        int read;
        while ((read = await reader.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
        {
            sb.Append(buffer, 0, read);
        }

        return sb.ToString().Trim();
    }
}
