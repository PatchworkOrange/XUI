using System.Net.Sockets;
using System.Runtime.CompilerServices;
using System.Text;

namespace XUI.Net;

public static class XWhois
{
    private static readonly Dictionary<string, string> TldServers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["com"] = "whois.verisign-grs.com",
        ["net"] = "whois.verisign-grs.com",
        ["org"] = "whois.pir.org",
        ["io"] = "whois.nic.io",
        ["dev"] = "whois.nic.google",
        ["app"] = "whois.nic.google",
        ["ai"] = "whois.nic.ai",
        ["co"] = "whois.nic.co",
        ["me"] = "whois.nic.me",
        ["uk"] = "whois.nic.uk",
        ["us"] = "whois.nic.us",
        ["ca"] = "whois.cira.ca",
        ["de"] = "whois.denic.de",
        ["fr"] = "whois.nic.fr",
        ["eu"] = "whois.eu",
        ["info"] = "whois.afilias.net",
        ["xyz"] = "whois.nic.xyz",
        ["tv"] = "whois.nic.tv",
        ["gg"] = "whois.gg"
    };

    public static async Task<string> QueryAsync(
        string domain,
        string? server = null,
        bool followReferral = true,
        int timeoutMs = 8000,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(domain, "domain");
        domain = domain.Trim().ToLowerInvariant();
        if (server == null)
        {
            server = ServerForDomain(domain);
        }

        string response = await AskAsync(server, domain, timeoutMs, ct).ConfigureAwait(continueOnCapturedContext: false);
        string referral = default;
        int num;
        if (followReferral)
        {
            referral = ParseReferral(response);
            if (referral != null)
            {
                num = ((!referral.Equals(server, StringComparison.OrdinalIgnoreCase)) ? 1 : 0);
                goto IL_012f;
            }
        }

        num = 0;
        goto IL_012f;
    IL_012f:
        if (num != 0)
        {
            try
            {
                string deeper = await AskAsync(referral, domain, timeoutMs, ct).ConfigureAwait(continueOnCapturedContext: false);
                if (deeper.Trim().Length > 0)
                {
                    response = $"{response}\n\n--- referral: {referral} ---\n{deeper}";
                }
            }
            catch (Exception ex) when (ex is SocketException || ex is IOException || ex is OperationCanceledException)
            {
            }
        }

        return response;
    }

    private static async Task<string> AskAsync(string server, string query, int timeoutMs, CancellationToken ct)
    {
        using TcpClient client = new TcpClient();
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(timeoutMs);
        await client.ConnectAsync(server, 43, timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
        string result;
        await using (NetworkStream ns = client.GetStream())
        {
            byte[] req = Encoding.ASCII.GetBytes(query + "\r\n");
            await ns.WriteAsync(req, timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
            using StreamReader reader = new StreamReader(ns, Encoding.UTF8);
            result = await reader.ReadToEndAsync(timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
        }

        return result;
    }

    public static string ServerForDomain(string domain)
    {
        int num = domain.LastIndexOf('.');
        string key = ((num >= 0) ? domain.Substring(num + 1) : domain);
        string value;
        return TldServers.TryGetValue(key, out value) ? value : "whois.iana.org";
    }

    public static string? ParseReferral(string response)
    {
        if (string.IsNullOrEmpty(response))
        {
            return null;
        }

        string[] array = response.Split('\n');
        foreach (string text in array)
        {
            string text2 = text.Trim();
            InlineArray4<string> buffer = default;
            buffer[0] = "Registrar WHOIS Server:";
            buffer[1] = "whois:";
            buffer[2] = "refer:";
            buffer[3] = "ReferralServer:";
            ReadOnlySpan<string> readOnlySpan = buffer;
            for (int j = 0; j < readOnlySpan.Length; j++)
            {
                string text3 = readOnlySpan[j];
                if (text2.StartsWith(text3, StringComparison.OrdinalIgnoreCase))
                {
                    string text4 = text2.Substring(text3.Length).Trim();
                    text4 = text4.Replace("whois://", "").Replace("rwhois://", "").Trim()
                        .TrimEnd('/');
                    int num = text4.IndexOf('/');
                    if (num >= 0)
                    {
                        text4 = text4.Substring(0, num);
                    }

                    int num2 = text4.IndexOf(':');
                    if (num2 >= 0)
                    {
                        text4 = text4.Substring(0, num2);
                    }

                    if (text4.Length > 0 && text4.Contains('.'))
                    {
                        return text4;
                    }
                }
            }
        }

        return null;
    }
}
