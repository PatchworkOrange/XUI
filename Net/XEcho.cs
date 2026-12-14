using System.Net.Sockets;

namespace XUI.Net;

public static class XEcho
{
    public static async Task<byte[]> EchoAsync(
        string host,
        byte[] payload,
        int port = 7,
        int timeoutMs = 6000,
        CancellationToken ct = default(CancellationToken))
    {
        using TcpClient client = new TcpClient();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        NetworkStream s = client.GetStream();
        await s.WriteAsync(payload, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        byte[] buf = new byte[payload.Length];
        int n;
        for (int off = 0; off < buf.Length; off += n)
        {
            n = await s.ReadAsync(buf.AsMemory(off), linked.Token).ConfigureAwait(continueOnCapturedContext: false);
            if (n == 0)
            {
                break;
            }
        }

        return buf;
    }
}
