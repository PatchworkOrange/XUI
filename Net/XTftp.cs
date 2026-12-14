using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public static class XTftp
{
    public static byte[] BuildRequest(string filename, bool write, string mode = "octet")
    {
        List<byte> list = new List<byte>
        {
            0,
            (byte)((!write) ? 1u : 2u)
        };
        list.AddRange(Encoding.ASCII.GetBytes(filename));
        list.Add(0);
        list.AddRange(Encoding.ASCII.GetBytes(mode));
        list.Add(0);
        return list.ToArray();
    }

    public static byte[] BuildAck(int block)
    {
        return new byte[4]
        {
            0,
            4,
            (byte)(block >> 8),
            (byte)(block & 0xFF)
        };
    }

    public static byte[] BuildData(int block, ReadOnlySpan<byte> data)
    {
        byte[] array = new byte[4 + data.Length];
        array[0] = 0;
        array[1] = 3;
        array[2] = (byte)(block >> 8);
        array[3] = (byte)(block & 0xFF);
        data.CopyTo(array.AsSpan(4));
        return array;
    }

    public static TftpPacket Parse(byte[] p)
    {
        TftpOpcode tftpOpcode = (TftpOpcode)((p[0] << 8) | p[1]);
        if (1 == 0)
        {
        }

        TftpPacket result = tftpOpcode switch
        {
            TftpOpcode.Data => new TftpPacket(tftpOpcode, (p[2] << 8) | p[3], p[4..]),
            TftpOpcode.Ack => new TftpPacket(tftpOpcode, (p[2] << 8) | p[3]),
            TftpOpcode.Error => new TftpPacket(
                tftpOpcode,
                0,
                null,
                (p[2] << 8) | p[3],
                Encoding.ASCII.GetString(p, 4, Math.Max(0, p.Length - 5))),
            _ => new TftpPacket(tftpOpcode),
        };
        if (1 == 0)
        {
        }

        return result;
    }

    public static async Task<byte[]> GetAsync(
        string host,
        string filename,
        int port = 69,
        int timeoutMs = 8000,
        CancellationToken ct = default(CancellationToken))
    {
        using UdpClient udp = new UdpClient();
        await udp
            .SendAsync(
                endPoint: new IPEndPoint(
                    (await Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false))[0],
                    port),
                datagram: BuildRequest(filename, write: false),
                cancellationToken: ct)
            .ConfigureAwait(continueOnCapturedContext: false);
        using MemoryStream ms = new MemoryStream();
        int expected = 1;
        while (true)
        {
            using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
            linked.CancelAfter(timeoutMs);
            UdpReceiveResult res = await udp.ReceiveAsync(linked.Token).ConfigureAwait(continueOnCapturedContext: false);
            TftpPacket pkt = Parse(res.Buffer);
            if (pkt.Opcode == TftpOpcode.Error)
            {
                throw new IOException($"TFTP error {pkt.ErrorCode}: {pkt.Message}");
            }

            if (pkt.Opcode == TftpOpcode.Data && pkt.Block == expected)
            {
                ms.Write(pkt.Data, 0, pkt.Data.Length);
                await udp.SendAsync(BuildAck(pkt.Block), res.RemoteEndPoint, ct).ConfigureAwait(continueOnCapturedContext: false);
                if (pkt.Data.Length < 512)
                {
                    break;
                }

                expected++;
            }
        }

        return ms.ToArray();
    }
}
