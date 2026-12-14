using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public static class XLineProtocol
{
    public static async Task<string> ReadAllAsync(string host, int port, string? send, int timeoutMs, CancellationToken ct)
    {
        using TcpClient client = new TcpClient();
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(timeoutMs);
        await client.ConnectAsync(host, port, linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        NetworkStream s = client.GetStream();
        if (send != null)
        {
            await s.WriteAsync(Encoding.ASCII.GetBytes(send), linked.Token).ConfigureAwait(continueOnCapturedContext: false);
        }

        using StreamReader sr = new StreamReader(s, Encoding.UTF8);
        return await sr.ReadToEndAsync(linked.Token).ConfigureAwait(continueOnCapturedContext: false);
    }
}
