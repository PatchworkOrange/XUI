using System.Net.Sockets;

namespace XUI.Net;

public static class XTimeProtocol
{
    private static readonly DateTime Epoch1900 = new DateTime(1900, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public static DateTime ParseTime32(ReadOnlySpan<byte> b)
    {
        uint num = (uint)((b[0] << 24) | (b[1] << 16) | (b[2] << 8) | b[3]);
        return Epoch1900.AddSeconds(num);
    }

    public static async Task<DateTime> GetTimeAsync(
        string host,
        int port = 37,
        int timeoutMs = 6000,
        CancellationToken ct = default(CancellationToken))
    {
        using TcpClient client = new TcpClient();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        byte[] buf = new byte[4];
        int off = 0;
        NetworkStream s = client.GetStream();
        int n;
        for (; off < 4; off += n)
        {
            n = await s.ReadAsync(buf.AsMemory(off), linked.Token).ConfigureAwait(continueOnCapturedContext: false);
            if (n == 0)
            {
                break;
            }
        }

        return ParseTime32(buf);
    }

    public static Task<string> GetDaytimeAsync(
        string host,
        int port = 13,
        int timeoutMs = 6000,
        CancellationToken ct = default(CancellationToken))
    {
        return XLineProtocol.ReadAllAsync(host, port, null, timeoutMs, ct);
    }
}
