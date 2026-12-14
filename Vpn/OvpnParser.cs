namespace XUI.Vpn;

/// <summary>
/// Tolerant .ovpn (OpenVPN client config) parser: directives, remotes,
/// inline block tag names (contents discarded), referenced-file existence
/// warnings, and basic validation (missing remote/client, weak cipher/auth).
/// </summary>
public static class OvpnParser
{
    private static readonly string[] KnownProtos = ["tcp", "udp", "tcp-client", "tcp-server", "udp-client", "udp-server"];

    public static OvpnProfileInfo ParseFile(string path)
    {
        string text = File.ReadAllText(path);
        string dir = Path.GetDirectoryName(Path.GetFullPath(path)) ?? ".";
        return ParseText(text, Path.GetFileNameWithoutExtension(path), path, dir);
    }

    public static OvpnProfileInfo ParseText(string text, string name, string path, string? baseDir = null)
    {
        var remotes = new List<OvpnRemote>();
        var inlineBlocks = new List<string>();
        var warnings = new List<string>();
        var errors = new List<string>();

        string? dev = null;
        string? proto = null;
        string? cipher = null;
        string? auth = null;
        string? caRef = null;
        string? certRef = null;
        string? keyRef = null;
        string? tlsAuthRef = null;
        bool hasClient = false;
        bool hasAuthUserPass = false;
        bool redirectGateway = false;

        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length == 0 || line.StartsWith('#') || line.StartsWith(';'))
            {
                continue;
            }

            if (line.StartsWith('<') && !line.StartsWith("</"))
            {
                int close = line.IndexOf('>');
                if (close > 1)
                {
                    string tag = line[1..close].Trim().ToLowerInvariant();
                    if (!inlineBlocks.Contains(tag))
                    {
                        inlineBlocks.Add(tag);
                    }

                    // Skip block body (contents are secrets — never retained).
                    while (i + 1 < lines.Length && !lines[i + 1].Contains("</" + tag + ">", StringComparison.OrdinalIgnoreCase))
                    {
                        i++;
                    }

                    i++; // closing tag line
                    continue;
                }
            }

            string[] parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0)
            {
                continue;
            }

            string keyword = parts[0].ToLowerInvariant();
            string Arg(int index) => parts.Length > index ? parts[index].Trim('"') : "";

            switch (keyword)
            {
                case "client":
                    hasClient = true;
                    break;
                case "dev":
                    dev = Arg(1);
                    break;
                case "proto":
                    proto = Arg(1);
                    break;
                case "cipher":
                    cipher = Arg(1);
                    break;
                case "auth":
                    auth = Arg(1);
                    break;
                case "ca":
                    caRef = Arg(1);
                    break;
                case "cert":
                    certRef = Arg(1);
                    break;
                case "key":
                    keyRef = Arg(1);
                    break;
                case "tls-auth":
                    tlsAuthRef = Arg(1);
                    break;
                case "auth-user-pass":
                    hasAuthUserPass = true;
                    break;
                case "redirect-gateway":
                    redirectGateway = true;
                    break;
                case "remote":
                    {
                        string host = Arg(1);
                        int? port = null;
                        string? remoteProto = null;
                        for (int p = 2; p < parts.Length; p++)
                        {
                            string token = parts[p].Trim('"');
                            if (int.TryParse(token, out int parsedPort) && port == null)
                            {
                                port = parsedPort;
                            }
                            else if (KnownProtos.Contains(token.ToLowerInvariant()))
                            {
                                remoteProto = token;
                            }
                        }

                        if (host.Length > 0)
                        {
                            remotes.Add(new OvpnRemote(host, port, remoteProto));
                        }

                        break;
                    }
            }
        }

        if (remotes.Count == 0)
        {
            errors.Add("No 'remote' directive — the client has no server to connect to.");
        }

        if (!hasClient)
        {
            warnings.Add("Missing 'client' directive (expected for client profiles).");
        }

        if (dev == null)
        {
            warnings.Add("Missing 'dev' directive (OpenVPN will assume 'tun').");
        }

        if (cipher != null && cipher.Equals("BF-CBC", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("Weak cipher BF-CBC is deprecated — migrate to AES-256-GCM or CHACHA20-POLY1305.");
        }

        if (auth != null && auth.Equals("MD5", StringComparison.OrdinalIgnoreCase))
        {
            warnings.Add("Weak auth hash MD5 — migrate to SHA256 or better.");
        }

        if (baseDir != null)
        {
            foreach ((string label, string? reference) in new[]
            {
                ("ca", caRef), ("cert", certRef), ("key", keyRef), ("tls-auth", tlsAuthRef),
            })
            {
                if (reference == null)
                {
                    continue;
                }

                string full = Path.IsPathRooted(reference) ? reference : Path.Combine(baseDir, reference);
                if (!File.Exists(full))
                {
                    warnings.Add($"Referenced {label} file not found: {reference}");
                }
            }
        }

        return new OvpnProfileInfo
        {
            Path = path,
            Name = name,
            Remotes = remotes,
            Dev = dev,
            Proto = proto,
            Cipher = cipher,
            Auth = auth,
            CaRef = caRef,
            CertRef = certRef,
            KeyRef = keyRef,
            TlsAuthRef = tlsAuthRef,
            InlineBlocks = inlineBlocks,
            HasAuthUserPass = hasAuthUserPass,
            RedirectGateway = redirectGateway,
            Warnings = warnings,
            Errors = errors,
            LineCount = lines.Length,
        };
    }
}
