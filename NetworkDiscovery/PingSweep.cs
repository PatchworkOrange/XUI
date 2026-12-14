using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace XUI.NetworkDiscovery;

/// <summary>
/// Parallel ICMP ping sweep over an IPv4 CIDR (or a short range), with reverse-DNS
/// naming (short timeout) and TTL capture. Down hosts are simply not returned.
/// </summary>
public static class PingSweep
{
    /// <summary>
    /// Expands "a.b.c.d/n" into host IPs (network/broadcast excluded for /0–/30).
    /// </summary>
    public static List<string> ExpandCidr(string cidr)
    {
        var parts = cidr.Trim().Split('/');
        if (parts.Length != 2 || !IPAddress.TryParse(parts[0], out var ip) ||
            ip.AddressFamily != AddressFamily.InterNetwork ||
            !int.TryParse(parts[1], out int prefix) || prefix < 0 || prefix > 32)
        {
            throw new ArgumentException($"Invalid CIDR notation: '{cidr}' (expected e.g. 192.168.1.0/24)", nameof(cidr));
        }

        uint addr = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(ip.GetAddressBytes());
        uint mask = prefix == 0 ? 0u : 0xFFFFFFFFu << (32 - prefix);
        uint network = addr & mask;
        uint broadcast = network | ~mask;
        var hosts = new List<string>();
        uint start = prefix >= 31 ? network : network + 1;
        uint end = prefix >= 31 ? broadcast : broadcast - 1;
        var buffer = new byte[4];
        for (uint a = start; a <= end && hosts.Count < 8192; a++)
        {
            System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(buffer, a);
            hosts.Add(new IPAddress(buffer).ToString());
        }

        return hosts;
    }

    /// <summary>
    /// Sweeps all hosts in <paramref name="cidr"/>; progress reports (completed, total).
    /// </summary>
    public static async Task<List<DiscoveredHost>> SweepAsync(
        string cidr,
        int timeoutMs = 1200,
        int parallelism = 64,
        IProgress<(int Done, int Total)>? progress = null,
        CancellationToken ct = default)
    {
        var hosts = ExpandCidr(cidr);
        var found = new List<DiscoveredHost>();
        var sync = new object();
        int done = 0;
        await Parallel.ForEachAsync(hosts, new ParallelOptions
        {
            MaxDegreeOfParallelism = Math.Max(1, parallelism),
            CancellationToken = ct,
        }, async (host, token) =>
        {
            DiscoveredHost? result = null;
            try
            {
                using var ping = new Ping();
                var reply = await ping.SendPingAsync(host, timeoutMs, Array.Empty<byte>(), new PingOptions())
                    .ConfigureAwait(false);
                if (reply.Status == IPStatus.Success)
                {
                    string? name = await ReverseDnsAsync(host).ConfigureAwait(false);
                    result = new DiscoveredHost(host, name, reply.RoundtripTime, reply.Options?.Ttl);
                }
            }
            catch (Exception ex) when (ex is PingException or InvalidOperationException or OperationCanceledException)
            {
                // Down/unreachable hosts simply produce no result.
            }

            lock (sync)
            {
                if (result != null)
                {
                    found.Add(result);
                }

                done++;
            }

            progress?.Report((done, hosts.Count));
        }).ConfigureAwait(false);
        found.Sort((a, b) => CompareIp(a.Ip, b.Ip));
        return found;
    }

    private static async Task<string?> ReverseDnsAsync(string ip)
    {
        try
        {
            var dnsTask = Dns.GetHostEntryAsync(ip);
            if (await Task.WhenAny(dnsTask, Task.Delay(800)).ConfigureAwait(false) != dnsTask)
            {
                return null;
            }

            var entry = await dnsTask.ConfigureAwait(false);
            return entry.HostName;
        }
        catch (Exception ex) when (ex is SocketException or ArgumentException)
        {
            return null;
        }
    }

    private static int CompareIp(string a, string b)
    {
        if (IPAddress.TryParse(a, out var ia) && IPAddress.TryParse(b, out var ib))
        {
            uint ua = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(ia.GetAddressBytes());
            uint ub = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(ib.GetAddressBytes());
            return ua.CompareTo(ub);
        }

        return string.Compare(a, b, StringComparison.Ordinal);
    }
}
