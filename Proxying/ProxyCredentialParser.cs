namespace XUI.Proxying;

/// <summary>
/// Parses credential-list lines: <c>user:pass</c> (password may contain colons) or bare <c>user</c>.
/// </summary>
public static class ProxyCredentialParser
{
    public static (List<ProxyCredential> Credentials, List<string> Errors) ParseText(string text) =>
        ParseLines(text.Replace("\r\n", "\n").Split('\n'));

    public static (List<ProxyCredential> Credentials, List<string> Errors) ParseLines(IEnumerable<string> lines)
    {
        var credentials = new List<ProxyCredential>();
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

            int colon = line.IndexOf(':');
            if (colon > 0)
            {
                credentials.Add(new ProxyCredential(line[..colon].Trim(), line[(colon + 1)..]));
            }
            else if (colon < 0 && !line.Contains(' '))
            {
                credentials.Add(new ProxyCredential(line, ""));
            }
            else
            {
                errors.Add($"Line {lineNo}: expected user:password ({line})");
            }
        }

        return (credentials, errors);
    }
}
