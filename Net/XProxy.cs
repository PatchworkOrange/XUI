using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public static class XProxy
{
    public static byte[] BuildSocks5Greeting(bool offerUserPass)
    {
        return (!offerUserPass) ? new byte[3] { 5, 1, 0 } : new byte[4] { 5, 2, 0, 2 };
    }

    public static byte[] BuildSocks5UserPass(string user, string pass)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(user);
        byte[] bytes2 = Encoding.UTF8.GetBytes(pass ?? "");
        if (bytes.Length > 255 || bytes2.Length > 255)
        {
            throw new ArgumentException("Credential too long for SOCKS5.");
        }

        byte[] array = new byte[3 + bytes.Length + bytes2.Length];
        array[0] = 1;
        array[1] = (byte)bytes.Length;
        bytes.CopyTo(array, 2);
        array[2 + bytes.Length] = (byte)bytes2.Length;
        bytes2.CopyTo(array, 3 + bytes.Length);
        return array;
    }

    public static byte[] BuildSocks5Connect(string host, int port)
    {
        List<byte> list = new List<byte> { 5, 1, 0 };
        if (IPAddress.TryParse(host, out IPAddress address))
        {
            byte[] addressBytes = address.GetAddressBytes();
            list.Add((byte)((address.AddressFamily != AddressFamily.InterNetworkV6) ? 1 : 4));
            list.AddRange(addressBytes);
        }
        else
        {
            byte[] bytes = Encoding.ASCII.GetBytes(host);
            if (bytes.Length > 255)
            {
                throw new ArgumentException("Host name too long.");
            }

            list.Add(3);
            list.Add((byte)bytes.Length);
            list.AddRange(bytes);
        }

        list.Add((byte)(port >> 8));
        list.Add((byte)(port & 0xFF));
        return list.ToArray();
    }

    public static string Socks5ReplyText(byte rep)
    {
        if (1 == 0)
        {
        }

        string result = rep switch
        {
            0 => "succeeded",
            1 => "general SOCKS server failure",
            2 => "connection not allowed by ruleset",
            3 => "network unreachable",
            4 => "host unreachable",
            5 => "connection refused",
            6 => "TTL expired",
            7 => "command not supported",
            8 => "address type not supported",
            _ => $"unknown error 0x{rep:X2}",
        };
        if (1 == 0)
        {
        }

        return result;
    }

    public static int Socks5ReplyLength(byte atyp, byte domainLen)
    {
        if (1 == 0)
        {
        }

        int result = atyp switch
        {
            1 => 10,
            4 => 22,
            3 => 5 + domainLen + 2,
            _ => 0,
        };
        if (1 == 0)
        {
        }

        return result;
    }

    public static byte[] BuildSocks4Connect(string host, int port, string? userId, bool allowRemoteDns)
    {
        List<byte> list = new List<byte>
        {
            4,
            1,
            (byte)(port >> 8),
            (byte)(port & 0xFF)
        };
        bool flag = IPAddress.TryParse(host, out IPAddress address) && address.AddressFamily == AddressFamily.InterNetwork;
        if (flag)
        {
            list.AddRange(address.GetAddressBytes());
        }
        else
        {
            if (!allowRemoteDns)
            {
                throw new ArgumentException("SOCKS4 needs a literal IPv4; use SOCKS4a for host names.");
            }

            list.AddRange(new byte[4] { 0, 0, 0, 1 });
        }

        list.AddRange(Encoding.ASCII.GetBytes(userId ?? ""));
        list.Add(0);
        if (!flag)
        {
            list.AddRange(Encoding.ASCII.GetBytes(host));
            list.Add(0);
        }

        return list.ToArray();
    }

    public static string Socks4ReplyText(byte cd)
    {
        if (1 == 0)
        {
        }

        string result = cd switch
        {
            90 => "request granted",
            91 => "request rejected or failed",
            92 => "rejected: identd not reachable",
            93 => "rejected: identd user mismatch",
            _ => $"unknown reply {cd}",
        };
        if (1 == 0)
        {
        }

        return result;
    }

    public static byte[] BuildHttpConnect(string host, int port, string? user, string? pass)
    {
        StringBuilder stringBuilder = new StringBuilder();
        stringBuilder.Append("CONNECT ").Append(host).Append(':')
            .Append(port)
            .Append(" HTTP/1.1\r\n");
        stringBuilder.Append("Host: ").Append(host).Append(':')
            .Append(port)
            .Append("\r\n");
        if (!string.IsNullOrEmpty(user))
        {
            string value = Convert.ToBase64String(Encoding.UTF8.GetBytes(user + ":" + pass));
            stringBuilder.Append("Proxy-Authorization: Basic ").Append(value).Append("\r\n");
        }

        stringBuilder.Append("Proxy-Connection: keep-alive\r\n\r\n");
        return Encoding.ASCII.GetBytes(stringBuilder.ToString());
    }

    public static int ParseHttpStatus(string response)
    {
        int num = response.IndexOf(' ');
        if (num < 0)
        {
            return -1;
        }

        int num2 = response.IndexOf(' ', num + 1);
        string text;
        if (num2 >= 0)
        {
            int num3 = num + 1;
            text = response.Substring(num3, num2 - num3);
        }
        else
        {
            text = response.Substring(num + 1);
        }

        string text2 = text;
        int result;
        return int.TryParse(text2.Trim(), out result) ? result : (-1);
    }

    public static async Task<TcpClient> ConnectAsync(
        XProxyInfo proxy,
        string targetHost,
        int targetPort,
        int timeoutMs = 15000,
        CancellationToken ct = default(CancellationToken))
    {
        TcpClient client = new TcpClient
        {
            NoDelay = true
        };
        try
        {
            using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
            linked.CancelAfter(timeoutMs);
            await client.ConnectAsync(proxy.Host, proxy.Port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
            NetworkStream s = client.GetStream();
            switch (proxy.Type)
            {
                case XProxyType.Http:
                    await HttpHandshake(s, targetHost, targetPort, proxy, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
                    break;
                case XProxyType.Socks4:
                case XProxyType.Socks4a:
                    await Socks4Handshake(s, targetHost, targetPort, proxy, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
                    break;
                default:
                    await Socks5Handshake(s, targetHost, targetPort, proxy, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
                    break;
            }

            return client;
        }
        catch
        {
            client.Dispose();
            throw;
        }
    }

    private static async Task HttpHandshake(NetworkStream s, string host, int port, XProxyInfo p, CancellationToken ct)
    {
        byte[] req = BuildHttpConnect(host, port, p.Username, p.Password);
        await s.WriteAsync(req, ct).ConfigureAwait(continueOnCapturedContext: false);
        StringBuilder sb = new StringBuilder();
        byte[] one = new byte[1];
        while (!sb.ToString().EndsWith("\r\n\r\n", StringComparison.Ordinal))
        {
            if (await s.ReadAsync(one, ct).ConfigureAwait(continueOnCapturedContext: false) == 0)
            {
                throw new IOException("Proxy closed during CONNECT.");
            }

            sb.Append((char)one[0]);
            if (sb.Length > 16384)
            {
                throw new IOException("CONNECT response too large.");
            }
        }

        int status = ParseHttpStatus(sb.ToString());
        if (status != 200)
        {
            throw new IOException($"HTTP proxy refused CONNECT (status {status}).");
        }
    }

    private static async Task Socks4Handshake(NetworkStream s, string host, int port, XProxyInfo p, CancellationToken ct)
    {
        byte[] req = BuildSocks4Connect(host, port, p.Username, p.Type == XProxyType.Socks4a);
        await s.WriteAsync(req, ct).ConfigureAwait(continueOnCapturedContext: false);
        byte[] reply = await ReadExact(s, 8, ct).ConfigureAwait(continueOnCapturedContext: false);
        if (reply[1] != 90)
        {
            throw new IOException("SOCKS4 proxy: " + Socks4ReplyText(reply[1]) + ".");
        }
    }

    private static async Task Socks5Handshake(NetworkStream s, string host, int port, XProxyInfo p, CancellationToken ct)
    {
        await s.WriteAsync(BuildSocks5Greeting(p.HasCredentials), ct).ConfigureAwait(continueOnCapturedContext: false);
        byte[] sel = await ReadExact(s, 2, ct).ConfigureAwait(continueOnCapturedContext: false);
        if (sel[0] != 5)
        {
            throw new IOException("Not a SOCKS5 proxy.");
        }

        if (sel[1] == 2)
        {
            if (!p.HasCredentials)
            {
                throw new IOException("Proxy requires authentication.");
            }

            await s.WriteAsync(BuildSocks5UserPass(p.Username, p.Password ?? ""), ct).ConfigureAwait(continueOnCapturedContext: false);
            if ((await ReadExact(s, 2, ct).ConfigureAwait(continueOnCapturedContext: false))[1] != 0)
            {
                throw new IOException("SOCKS5 authentication failed.");
            }
        }
        else if (sel[1] != 0)
        {
            throw new IOException("SOCKS5 proxy rejected all auth methods.");
        }

        await s.WriteAsync(BuildSocks5Connect(host, port), ct).ConfigureAwait(continueOnCapturedContext: false);
        byte[] head = await ReadExact(s, 4, ct).ConfigureAwait(continueOnCapturedContext: false);
        if (head[1] != 0)
        {
            throw new IOException("SOCKS5 proxy: " + Socks5ReplyText(head[1]) + ".");
        }

        byte b = head[3];
        if (1 == 0)
        {
        }

        int num = b switch
        {
            1 => 6,
            4 => 18,
            3 => 1,
            _ => throw new IOException("SOCKS5 unknown ATYP in reply."),
        };
        if (1 == 0)
        {
        }

        int remaining = num;
        byte[] tail = await ReadExact(s, remaining, ct).ConfigureAwait(continueOnCapturedContext: false);
        if (head[3] == 3)
        {
            await ReadExact(s, tail[0] + 2, ct).ConfigureAwait(continueOnCapturedContext: false);
        }
    }

    private static async Task<byte[]> ReadExact(NetworkStream s, int count, CancellationToken ct)
    {
        byte[] buf = new byte[count];
        int n;
        for (int off = 0; off < count; off += n)
        {
            n = await s.ReadAsync(buf.AsMemory(off, count - off), ct).ConfigureAwait(continueOnCapturedContext: false);
            if (n == 0)
            {
                throw new IOException("Proxy closed the connection.");
            }
        }

        return buf;
    }
}
