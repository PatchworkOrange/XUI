using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public static class XDns
{
    public static byte[] EncodeName(string name)
    {
        List<byte> list = new List<byte>();
        string[] array = name.Trim('.').Split('.', StringSplitOptions.RemoveEmptyEntries);
        foreach (string s in array)
        {
            byte[] bytes = Encoding.ASCII.GetBytes(s);
            if (bytes.Length > 63)
            {
                throw new ArgumentException("DNS label exceeds 63 bytes.");
            }

            list.Add((byte)bytes.Length);
            list.AddRange(bytes);
        }

        list.Add(0);
        return list.ToArray();
    }

    public static byte[] BuildQuery(string name, XDnsType type, ushort id, bool recursionDesired = true)
    {
        List<byte> list = new List<byte>
        {
            (byte)(id >> 8),
            (byte)(id & 0xFF),
            (byte)(recursionDesired ? 1u : 0u),
            0,
            0,
            1,
            0,
            0,
            0,
            0,
            0,
            0
        };
        list.AddRange(EncodeName(name));
        list.Add((byte)((int)type >> 8));
        list.Add((byte)(type & XDnsType.ANY));
        list.AddRange(new byte[2] { 0, 1 });
        return list.ToArray();
    }

    public static string ReverseName(IPAddress ip)
    {
        byte[] addressBytes = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetwork)
        {
            return $"{addressBytes[3]}.{addressBytes[2]}.{addressBytes[1]}.{addressBytes[0]}.in-addr.arpa";
        }

        StringBuilder stringBuilder = new StringBuilder();
        for (int num = addressBytes.Length - 1; num >= 0; num--)
        {
            stringBuilder.Append((addressBytes[num] & 0xF).ToString("x")).Append('.');
            stringBuilder.Append((addressBytes[num] >> 4).ToString("x")).Append('.');
        }

        stringBuilder.Append("ip6.arpa");
        return stringBuilder.ToString();
    }

    public static XDnsMessage Parse(byte[] msg)
    {
        if (msg.Length < 12)
        {
            throw new FormatException("DNS message too short.");
        }

        ushort id = (ushort)((msg[0] << 8) | msg[1]);
        bool isResponse = (msg[2] & 0x80) != 0;
        bool truncated = (msg[2] & 2) != 0;
        int responseCode = msg[3] & 0xF;
        int num = (msg[4] << 8) | msg[5];
        int count = (msg[6] << 8) | msg[7];
        int count2 = (msg[8] << 8) | msg[9];
        int count3 = (msg[10] << 8) | msg[11];
        int off = 12;
        List<(string, XDnsType)> list = new List<(string, XDnsType)>();
        for (int i = 0; i < num; i++)
        {
            string item = ReadName(msg, ref off);
            XDnsType item2 = (XDnsType)((msg[off] << 8) | msg[off + 1]);
            off += 4;
            list.Add((item, item2));
        }

        List<XDnsRecord> answers = ReadRecords(msg, ref off, count);
        List<XDnsRecord> authorities = ReadRecords(msg, ref off, count2);
        List<XDnsRecord> additionals = ReadRecords(msg, ref off, count3);
        return new XDnsMessage(id, isResponse, truncated, responseCode, list, answers, authorities, additionals);
    }

    private static List<XDnsRecord> ReadRecords(byte[] msg, ref int off, int count)
    {
        List<XDnsRecord> list = new List<XDnsRecord>(count);
        for (int i = 0; i < count; i++)
        {
            if (off >= msg.Length)
            {
                break;
            }

            string name = ReadName(msg, ref off);
            XDnsType type = (XDnsType)((msg[off] << 8) | msg[off + 1]);
            int ttl = (msg[off + 4] << 24) | (msg[off + 5] << 16) | (msg[off + 6] << 8) | msg[off + 7];
            int num = (msg[off + 8] << 8) | msg[off + 9];
            off += 10;
            int num2 = off;
            list.Add(ParseRecord(msg, name, type, ttl, num2, num));
            off = num2 + num;
        }

        return list;
    }

    private static XDnsRecord ParseRecord(byte[] msg, string name, XDnsType type, int ttl, int rd, int len)
    {
        switch (type)
        {
            case XDnsType.A:
                return new XDnsRecord(name, type, ttl, new IPAddress(msg[rd..(rd + 4)]).ToString());
            case XDnsType.AAAA:
                return new XDnsRecord(name, type, ttl, new IPAddress(msg[rd..(rd + 16)]).ToString());
            case XDnsType.NS:
            case XDnsType.CNAME:
            case XDnsType.PTR:
                {
                    int off4 = rd;
                    return new XDnsRecord(name, type, ttl, ReadName(msg, ref off4));
                }

            case XDnsType.MX:
                {
                    int preference2 = (msg[rd] << 8) | msg[rd + 1];
                    int off3 = rd + 2;
                    string text2 = ReadName(msg, ref off3);
                    return new XDnsRecord(name, type, ttl, text2, preference2, 0, 0, text2);
                }

            case XDnsType.TXT:
                {
                    StringBuilder stringBuilder = new StringBuilder();
                    int i = rd;
                    int num3;
                    for (int num2 = rd + len; i < num2; i += num3)
                    {
                        num3 = msg[i++];
                        stringBuilder.Append(Encoding.UTF8.GetString(msg, i, num3));
                    }

                    return new XDnsRecord(name, type, ttl, stringBuilder.ToString());
                }

            case XDnsType.SRV:
                {
                    int preference = (msg[rd] << 8) | msg[rd + 1];
                    int weight = (msg[rd + 2] << 8) | msg[rd + 3];
                    int num = (msg[rd + 4] << 8) | msg[rd + 5];
                    int off2 = rd + 6;
                    string text = ReadName(msg, ref off2);
                    return new XDnsRecord(name, type, ttl, $"{text}:{num}", preference, weight, num, text);
                }

            case XDnsType.SOA:
                {
                    int off = rd;
                    string value = ReadName(msg, ref off);
                    string value2 = ReadName(msg, ref off);
                    long value3 = ReadU32(msg, off);
                    return new XDnsRecord(name, type, ttl, $"{value} {value2} {value3}");
                }

            default:
                return new XDnsRecord(name, type, ttl, Convert.ToHexString(msg, rd, len));
        }
    }

    private static long ReadU32(byte[] m, int o)
    {
        return (long)(((ulong)m[o] << 24) | ((ulong)m[o + 1] << 16) | ((ulong)m[o + 2] << 8) | m[o + 3]);
    }

    public static string ReadName(byte[] msg, ref int off)
    {
        List<string> list = new List<string>();
        int num = off;
        bool flag = false;
        int num2 = 0;
        while (true)
        {
            if (++num2 > 128)
            {
                throw new FormatException("DNS name loop.");
            }

            int num3 = msg[num];
            if (num3 == 0)
            {
                break;
            }

            if ((num3 & 0xC0) == 192)
            {
                int num4 = ((num3 & 0x3F) << 8) | msg[num + 1];
                if (!flag)
                {
                    off = num + 2;
                }

                num = num4;
                flag = true;
            }
            else
            {
                num++;
                list.Add(Encoding.ASCII.GetString(msg, num, num3));
                num += num3;
            }
        }

        num++;
        if (!flag)
        {
            off = num;
        }

        return string.Join('.', list);
    }

    public static async Task<XDnsMessage> QueryAsync(
        string name,
        XDnsType type,
        string server = "1.1.1.1",
        int port = 53,
        int timeoutMs = 4000,
        CancellationToken ct = default(CancellationToken))
    {
        ushort id = (ushort)Random.Shared.Next(1, 65535);
        byte[] query = BuildQuery(name, type, id);
        IPEndPoint serverEp = new IPEndPoint(IPAddress.Parse(server), port);
        using Socket udp = new Socket(serverEp.AddressFamily, SocketType.Dgram, ProtocolType.Udp);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await udp.SendToAsync(query, SocketFlags.None, serverEp, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        byte[] buf = new byte[4096];
        byte[] reply = buf[..(await udp
            .ReceiveFromAsync(
                remoteEndPoint: new IPEndPoint(IPAddress.Any, 0),
                buffer: buf,
                socketFlags: SocketFlags.None,
                cancellationToken: linked.Token)
            .ConfigureAwait(continueOnCapturedContext: false)).ReceivedBytes];
        XDnsMessage msg = Parse(reply);
        if (!msg.Truncated)
        {
            return msg;
        }

        return await QueryTcpAsync(query, serverEp, timeoutMs, ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    private static async Task<XDnsMessage> QueryTcpAsync(byte[] query, IPEndPoint server, int timeoutMs, CancellationToken ct)
    {
        using TcpClient tcp = new TcpClient();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await tcp.ConnectAsync(server.Address, server.Port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        NetworkStream s = tcp.GetStream();
        byte[] framed = new byte[query.Length + 2];
        framed[0] = (byte)(query.Length >> 8);
        framed[1] = (byte)(query.Length & 0xFF);
        query.CopyTo(framed, 2);
        await s.WriteAsync(framed, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        byte[] lenBuf = new byte[2];
        await ReadExact(s, lenBuf, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        int len = (lenBuf[0] << 8) | lenBuf[1];
        byte[] body = new byte[len];
        await ReadExact(s, body, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        return Parse(body);
    }

    private static async Task ReadExact(NetworkStream s, byte[] buf, CancellationToken ct)
    {
        int n;
        for (int off = 0; off < buf.Length; off += n)
        {
            n = await s.ReadAsync(buf.AsMemory(off), ct).ConfigureAwait(continueOnCapturedContext: false);
            if (n == 0)
            {
                throw new IOException("DNS/TCP stream closed early.");
            }
        }
    }

    public static async Task<List<IPAddress>> ResolveAsync(
        string host,
        string server = "1.1.1.1",
        CancellationToken ct = default(CancellationToken))
    {
        List<IPAddress> result = new List<IPAddress>();
        XDnsType[] array = new XDnsType[2]
        {
            XDnsType.A,
            XDnsType.AAAA
        };
        foreach (XDnsType t in array)
        {
            foreach (XDnsRecord r in (await QueryAsync(
                host,
                t,
                server,
                53,
                4000,
                ct).ConfigureAwait(continueOnCapturedContext: false)).Answers)
            {
                if ((r.Type == XDnsType.A || r.Type == XDnsType.AAAA) && IPAddress.TryParse(r.Data, out IPAddress ip))
                {
                    result.Add(ip);
                }

                ip = null;
            }
        }

        return result;
    }
}
