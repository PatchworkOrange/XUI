namespace XUI.Proxying;

/// <summary>
/// Parses common proxy-list line formats:
/// <c>host:port</c>, <c>scheme://host:port</c>, <c>user:pass@host:port</c>,
/// <c>scheme://user:pass@host:port</c>, <c>host:port:user:pass</c>,
/// <c>user:pass:host:port</c>, and IPv6 <c>[::1]:8080</c>.
/// Blank lines and #-comments are skipped.
/// </summary>
public static class ProxyListParser
{
    private static readonly string[] Schemes = ["http", "https", "socks5", "socks4"];

    public static (List<ProxyEndpoint> Proxies, List<string> Errors) ParseText(string text) =>
        ParseLines(text.Replace("\r\n", "\n").Split('\n'));

    public static (List<ProxyEndpoint> Proxies, List<string> Errors) ParseLines(IEnumerable<string> lines)
    {
        var proxies = new List<ProxyEndpoint>();
        var errors = new List<string>();
        int lineNo = 0;
        foreach (string raw in lines)
        {
            lineNo++;
            string line = raw.Trim();
            if (line.Length == 0 || line.StartsWith('#'))
            {
                continue;
            }

            if (TryParse(line, out var endpoint, out string error))
            {
                proxies.Add(endpoint!);
            }
            else
            {
                errors.Add($"Line {lineNo}: {error} ({line})");
            }
        }

        return (proxies, errors);
    }

    public static bool TryParse(string line, out ProxyEndpoint? endpoint, out string error)
    {
        endpoint = null;
        error = "";
        string text = line.Trim();
        if (text.Length == 0)
        {
            error = "empty";
            return false;
        }

        string scheme = "http";
        int schemeSep = text.IndexOf("://", StringComparison.Ordinal);
        if (schemeSep > 0)
        {
            scheme = text[..schemeSep].ToLowerInvariant();
            if (!Schemes.Contains(scheme))
            {
                error = $"unsupported scheme '{scheme}'";
                return false;
            }

            text = text[(schemeSep + 3)..];
        }

        string? username = null;
        string? password = null;
        int at = text.LastIndexOf('@');
        if (at > 0)
        {
            string userInfo = text[..at];
            text = text[(at + 1)..];
            int colon = userInfo.IndexOf(':');
            if (colon >= 0)
            {
                username = Uri.UnescapeDataString(userInfo[..colon]);
                password = Uri.UnescapeDataString(userInfo[(colon + 1)..]);
            }
            else
            {
                username = Uri.UnescapeDataString(userInfo);
            }
        }

        string host;
        int port;
        if (text.StartsWith('['))
        {
            int close = text.IndexOf(']');
            if (close < 0)
            {
                error = "unterminated IPv6 literal";
                return false;
            }

            host = text[1..close];
            if (close + 1 >= text.Length || text[close + 1] != ':'
                || !int.TryParse(text[(close + 2)..], out port))
            {
                error = "expected [ipv6]:port";
                return false;
            }
        }
        else
        {
            string[] parts = text.Split(':');
            switch (parts.Length)
            {
                case 2:
                    host = parts[0];
                    if (!int.TryParse(parts[1], out port))
                    {
                        error = "port is not a number";
                        return false;
                    }

                    break;
                case 3:
                    if (int.TryParse(parts[1], out int p3))
                    {
                        // host:port:user
                        host = parts[0];
                        port = p3;
                        username ??= parts[2];
                    }
                    else
                    {
                        // user:pass:host (port defaults by scheme)
                        username ??= parts[0];
                        password ??= parts[1];
                        host = parts[2];
                        port = DefaultPort(scheme);
                    }

                    break;
                case 4:
                    if (int.TryParse(parts[1], out int p4))
                    {
                        host = parts[0];
                        port = p4;
                        username ??= parts[2];
                        password ??= parts[3];
                    }
                    else if (int.TryParse(parts[3], out int p4b))
                    {
                        username ??= parts[0];
                        password ??= parts[1];
                        host = parts[2];
                        port = p4b;
                    }
                    else
                    {
                        error = "no numeric port field";
                        return false;
                    }

                    break;
                default:
                    error = $"expected host:port format, got {parts.Length} fields";
                    return false;
            }
        }

        if (string.IsNullOrWhiteSpace(host) || host.Contains(' ') || host.Contains('/'))
        {
            error = "invalid host";
            return false;
        }

        if (port < 1 || port > 65535)
        {
            error = $"port {port} out of range";
            return false;
        }

        endpoint = new ProxyEndpoint(scheme, host.Trim(), port, username, password);
        return true;
    }

    private static int DefaultPort(string scheme) => scheme switch
    {
        "https" => 443,
        "socks5" or "socks4" => 1080,
        _ => 80,
    };
}
