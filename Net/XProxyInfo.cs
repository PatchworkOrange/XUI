namespace XUI.Net;

public sealed record XProxyInfo(XProxyType Type, string Host, int Port, string? Username = null, string? Password = null)
{
    public bool HasCredentials => !string.IsNullOrEmpty(Username);

    public static XProxyInfo Parse(string s)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(s, "s");
        XProxyType type = XProxyType.Socks5;
        string text = s;
        int num = s.IndexOf("://", StringComparison.Ordinal);
        if (num >= 0)
        {
            string text2 = s.Substring(0, num).ToLowerInvariant();
            if (1 == 0)
            {
            }

            XProxyType xProxyType;
            switch (text2)
            {
                case "http":
                case "https":
                    xProxyType = XProxyType.Http;
                    break;
                case "socks4":
                    xProxyType = XProxyType.Socks4;
                    break;
                case "socks4a":
                    xProxyType = XProxyType.Socks4a;
                    break;
                case "socks":
                case "socks5":
                case "socks5h":
                    xProxyType = XProxyType.Socks5;
                    break;
                default:
                    xProxyType = XProxyType.Socks5;
                    break;
            }

            if (1 == 0)
            {
            }

            type = xProxyType;
            text = s.Substring(num + 3);
        }

        string username = null;
        string password = null;
        int num2 = text.LastIndexOf('@');
        if (num2 >= 0)
        {
            string text3 = text.Substring(0, num2);
            text = text.Substring(num2 + 1);
            int num3 = text3.IndexOf(':');
            if (num3 >= 0)
            {
                username = text3.Substring(0, num3);
                password = text3.Substring(num3 + 1);
            }
            else
            {
                username = text3;
            }
        }

        int num4 = text.LastIndexOf(':');
        if (num4 < 0)
        {
            throw new FormatException("Proxy needs host:port.");
        }

        string host = text.Substring(0, num4);
        int port = int.Parse(text.Substring(num4 + 1));
        return new XProxyInfo(type, host, port, username, password);
    }
}
