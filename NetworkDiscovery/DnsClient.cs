using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.NetworkDiscovery;

/// <summary>
/// Minimal DNS-over-UDP client: builds wire-format queries and decodes answers
/// (A, AAAA, CNAME, NS, PTR, MX, TXT, SRV, SOA) including name compression.
/// </summary>
public static class DnsClient
{
    private static readonly Dictionary<int, string> TypeNames = new()
    {
        [1] = "A",
        [2] = "NS",
        [5] = "CNAME",
        [6] = "SOA",
        [12] = "PTR",
        [15] = "MX",
        [16] = "TXT",
        [28] = "AAAA",
        [33] = "SRV",
        [255] = "ANY",
    };

    public static int TypeCode(string name) =>
        TypeNames.FirstOrDefault(kv => string.Equals(kv.Value, name, StringComparison.OrdinalIgnoreCase)).Key;

    public static async Task<List<DnsRecord>> QueryAsync(string server, string name, int qtype, int timeoutMs = 4000)
    {
        byte[] question = BuildQuery(name.Trim().TrimEnd('.'), qtype, out ushort id);
        var remote = new IPEndPoint(IPAddress.Parse(server), 53);
        using var udp = new UdpClient(AddressFamily.InterNetwork);
        udp.Client.ReceiveTimeout = timeoutMs;
        await udp.SendAsync(question, question.Length, remote).ConfigureAwait(false);
        using var cts = new CancellationTokenSource(timeoutMs + 1000);
        var result = await udp.ReceiveAsync(cts.Token).ConfigureAwait(false);
        byte[] buffer = result.Buffer;
        // TC bit (flags byte 2, bit 1): response truncated at 512 bytes — retry over TCP.
        if (buffer.Length >= 3 && (buffer[2] & 0x02) != 0)
        {
            buffer = await QueryTcpAsync(server, question, timeoutMs).ConfigureAwait(false);
        }

        return ParseResponse(buffer, id, qtype);
    }

    private static async Task<byte[]> QueryTcpAsync(string server, byte[] packet, int timeoutMs)
    {
        using var tcp = new TcpClient(AddressFamily.InterNetwork);
        var connect = tcp.ConnectAsync(server, 53);
        if (await Task.WhenAny(connect, Task.Delay(timeoutMs)).ConfigureAwait(false) != connect)
        {
            throw new TimeoutException("DNS TCP connect timed out");
        }

        await connect.ConfigureAwait(false);
        using var stream = tcp.GetStream();
        stream.ReadTimeout = timeoutMs;
        stream.WriteTimeout = timeoutMs;
        await stream.WriteAsync(new[] { (byte)(packet.Length >> 8), (byte)packet.Length }).ConfigureAwait(false);
        await stream.WriteAsync(packet).ConfigureAwait(false);
        var lenBuf = new byte[2];
        await stream.ReadExactlyAsync(lenBuf).ConfigureAwait(false);
        int len = (lenBuf[0] << 8) | lenBuf[1];
        var response = new byte[len];
        await stream.ReadExactlyAsync(response).ConfigureAwait(false);
        return response;
    }

    private static byte[] BuildQuery(string host, int qtype, out ushort id)
    {
        id = (ushort)Random.Shared.Next(ushort.MaxValue);
        using var ms = new MemoryStream();
        using var bw = new BinaryWriter(ms);
        bw.Write(IPAddress.HostToNetworkOrder((short)id));
        bw.Write(IPAddress.HostToNetworkOrder((short)0x0100)); // RD
        bw.Write(IPAddress.HostToNetworkOrder((short)1));      // QDCOUNT
        bw.Write(IPAddress.HostToNetworkOrder((short)0));      // ANCOUNT
        bw.Write(IPAddress.HostToNetworkOrder((short)0));      // NSCOUNT
        bw.Write(IPAddress.HostToNetworkOrder((short)0));      // ARCOUNT
        foreach (string label in host.Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            byte[] bytes = Encoding.ASCII.GetBytes(label);
            bw.Write((byte)bytes.Length);
            bw.Write(bytes);
        }

        bw.Write((byte)0);
        bw.Write(IPAddress.HostToNetworkOrder((short)qtype));
        bw.Write(IPAddress.HostToNetworkOrder((short)1)); // CLASS IN
        bw.Flush();
        return ms.ToArray();
    }

    private static ushort U16(byte[] buf, int offset) =>
        (ushort)((buf[offset] << 8) | buf[offset + 1]);

    private static uint U32(byte[] buf, int offset) =>
        ((uint)buf[offset] << 24) | ((uint)buf[offset + 1] << 16) | ((uint)buf[offset + 2] << 8) | buf[offset + 3];

    private static string ReadName(byte[] buf, ref int offset)
    {
        var sb = new StringBuilder();
        int next = -1;
        int guard = 0;
        while (true)
        {
            if (offset >= buf.Length || ++guard > 128)
            {
                break;
            }

            int len = buf[offset];
            if (len == 0)
            {
                offset++;
                break;
            }

            if ((len & 0xC0) == 0xC0)
            {
                int pointer = ((len & 0x3F) << 8) | buf[offset + 1];
                if (next < 0)
                {
                    next = offset + 2;
                }

                offset = pointer;
                continue;
            }

            if (offset + 1 + len > buf.Length)
            {
                break;
            }

            if (sb.Length > 0)
            {
                sb.Append('.');
            }

            sb.Append(Encoding.ASCII.GetString(buf, offset + 1, len));
            offset += 1 + len;
        }

        if (next >= 0)
        {
            offset = next;
        }

        return sb.ToString();
    }

    private static List<DnsRecord> ParseResponse(byte[] buf, ushort expectedId, int qtype)
    {
        var records = new List<DnsRecord>();
        if (buf.Length < 12)
        {
            return records;
        }

        ushort id = U16(buf, 0);
        if (id != expectedId)
        {
            return records;
        }

        ushort flags = U16(buf, 2);
        int rcode = flags & 0xF;
        int qd = U16(buf, 4);
        int an = U16(buf, 6);
        int ns = U16(buf, 8);
        int ar = U16(buf, 10);
        int offset = 12;
        for (int i = 0; i < qd; i++)
        {
            ReadName(buf, ref offset);
            offset += 4;
        }

        void ReadSection(int count)
        {
            for (int i = 0; i < count; i++)
            {
                if (offset >= buf.Length)
                {
                    return;
                }

                string name = ReadName(buf, ref offset);
                if (offset + 10 > buf.Length)
                {
                    return;
                }

                int type = U16(buf, offset);
                offset += 2;
                offset += 2; // CLASS
                uint ttl = U32(buf, offset);
                offset += 4;
                int rdlen = U16(buf, offset);
                offset += 2;
                if (offset + rdlen > buf.Length)
                {
                    return;
                }

                string typeName = TypeNames.GetValueOrDefault(type, type.ToString());
                string data = DecodeRdata(buf, offset, rdlen, type);
                records.Add(new DnsRecord(name, typeName, (int)ttl, data));
                offset += rdlen;
            }
        }

        ReadSection(an);
        // Authority/Additional only matter for some diagnostics; include them too.
        ReadSection(ns);
        ReadSection(ar);
        if (records.Count == 0 && rcode != 0)
        {
            records.Add(new DnsRecord("", "RCODE", 0, $"Response code {rcode}"));
        }

        return records;
    }

    private static string DecodeRdata(byte[] buf, int offset, int length, int type)
    {
        try
        {
            switch (type)
            {
                case 1: // A
                    return length == 4 ? new IPAddress(buf.AsSpan(offset, 4)).ToString() : Convert.ToHexString(buf, offset, length);
                case 28: // AAAA
                    return length == 16 ? new IPAddress(buf.AsSpan(offset, 16)).ToString() : Convert.ToHexString(buf, offset, length);
                case 2:
                case 5:
                case 12: // NS, CNAME, PTR
                    {
                        int o = offset;
                        return ReadName(buf, ref o);
                    }

                case 15: // MX
                    {
                        int pref = U16(buf, offset);
                        int o = offset + 2;
                        return $"{pref} {ReadName(buf, ref o)}";
                    }

                case 16: // TXT
                    {
                        var parts = new List<string>();
                        int o = offset;
                        int end = offset + length;
                        while (o < end)
                        {
                            int len = buf[o++];
                            if (o + len > end)
                            {
                                break;
                            }

                            parts.Add(Encoding.UTF8.GetString(buf, o, len));
                            o += len;
                        }

                        return string.Join(" ", parts);
                    }

                case 33: // SRV
                    {
                        int pri = U16(buf, offset);
                        int weight = U16(buf, offset + 2);
                        int port = U16(buf, offset + 4);
                        int o = offset + 6;
                        return $"{pri} {weight} {port} {ReadName(buf, ref o)}";
                    }

                case 6: // SOA
                    {
                        int o = offset;
                        string mname = ReadName(buf, ref o);
                        string rname = ReadName(buf, ref o);
                        return $"{mname} {rname} serial={U32(buf, o)}";
                    }

                default:
                    return Convert.ToHexString(buf, offset, length);
            }
        }
        catch (Exception ex) when (ex is IndexOutOfRangeException or ArgumentException)
        {
            return Convert.ToHexString(buf, offset, length);
        }
    }
}
