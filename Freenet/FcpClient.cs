using System.Net.Sockets;
using System.Text;

namespace XUI.Freenet;

/// <summary>
/// Minimal FCP (Freenet Client Protocol) handshake client for talking to a
/// locally running Freenet node on 127.0.0.1:9481. Read-only hello exchange.
/// </summary>
public static class FcpClient
{
    public static async Task<FcpNodeInfo> HelloAsync(
        string host = "127.0.0.1",
        int port = 9481,
        string identifier = "FredNext64",
        int timeoutSeconds = 5,
        CancellationToken ct = default)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds)));

        using var client = new TcpClient();
        await client.ConnectAsync(host, port, timeoutCts.Token).ConfigureAwait(false);
        await using var stream = client.GetStream();

        string hello =
            "ClientHello\n" +
            $"Identifier={identifier}\n" +
            "ExpectedVersion=2.0\n" +
            "EndMessage\n\n";
        byte[] helloBytes = Encoding.ASCII.GetBytes(hello);
        await stream.WriteAsync(helloBytes, timeoutCts.Token).ConfigureAwait(false);

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using var reader = new StreamReader(stream, Encoding.ASCII, leaveOpen: true);
        while (true)
        {
            string? line = await reader.ReadLineAsync(timeoutCts.Token).ConfigureAwait(false);
            if (line == null)
            {
                break;
            }

            line = line.Trim();
            if (line.Length == 0)
            {
                continue;
            }

            if (line.Equals("EndMessage", StringComparison.OrdinalIgnoreCase))
            {
                break;
            }

            int eq = line.IndexOf('=');
            if (eq > 0)
            {
                fields[line[..eq].Trim()] = line[(eq + 1)..].Trim();
            }
        }

        return new FcpNodeInfo(fields);
    }
}
