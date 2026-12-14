using System.Net.Sockets;

namespace XUI.NetworkDiscovery;

/// <summary>
/// TCP connect port probing for common services (parallel, short timeouts).
/// </summary>
public static class PortProbe
{
    public static readonly (int Port, string Service)[] CommonPorts =
    [
        (21, "FTP"), (22, "SSH"), (23, "Telnet"), (25, "SMTP"), (53, "DNS"),
        (80, "HTTP"), (110, "POP3"), (139, "NetBIOS"), (143, "IMAP"), (443, "HTTPS"),
        (445, "SMB"), (993, "IMAPS"), (995, "POP3S"), (1723, "PPTP"), (3306, "MySQL"),
        (3389, "RDP"), (5432, "PostgreSQL"), (5900, "VNC"), (6379, "Redis"),
        (8080, "HTTP proxy"), (8443, "HTTPS alt"), (27017, "MongoDB"),
    ];

    public static async Task<List<PortResult>> ProbeAsync(
        string ip,
        IEnumerable<(int Port, string Service)>? ports = null,
        int timeoutMs = 700,
        CancellationToken ct = default)
    {
        var list = (ports ?? CommonPorts).ToList();
        var results = new List<PortResult>();
        await Parallel.ForEachAsync(list, new ParallelOptions
        {
            MaxDegreeOfParallelism = 32,
            CancellationToken = ct,
        }, async (entry, token) =>
        {
            bool open = false;
            try
            {
                using var client = new TcpClient();
                var connect = client.ConnectAsync(ip, entry.Port, token).AsTask();
                open = await Task.WhenAny(connect, Task.Delay(timeoutMs, token)).ConfigureAwait(false) == connect &&
                       client.Connected;
            }
            catch (Exception ex) when (ex is SocketException or InvalidOperationException or OperationCanceledException)
            {
                open = false;
            }

            lock (results)
            {
                results.Add(new PortResult(entry.Port, entry.Service, open));
            }
        }).ConfigureAwait(false);
        results.Sort((a, b) => a.Port.CompareTo(b.Port));
        return results;
    }
}
