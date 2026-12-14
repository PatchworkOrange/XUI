using System.Net;
using System.Net.Sockets;

namespace XUI.Net;

public static class XMdns
{
    public const string MulticastAddress = "224.0.0.251";

    public const int MulticastPort = 5353;

    public const string ServiceEnumerator = "_services._dns-sd._udp.local";

    public static byte[] BuildQuery(string name, XDnsType type = XDnsType.PTR)
    {
        return XDns.BuildQuery(name, type, 0, recursionDesired: false);
    }

    public static List<MdnsService> ExtractServices(XDnsMessage msg)
    {
        List<XDnsRecord> source = msg.Answers.Concat(msg.Additionals).ToList();
        IEnumerable<string> enumerable = (from r in source
                                          where r.Type == XDnsType.PTR
                                          select r.Data).Distinct();
        List<MdnsService> list = new List<MdnsService>();
        foreach (string instance in enumerable)
        {
            XDnsRecord xDnsRecord = source.FirstOrDefault((XDnsRecord r) => r.Type == XDnsType.SRV && r.Name == instance);
            string[] txt = (from r in source
                            where r.Type == XDnsType.TXT && r.Name == instance
                            select r.Data).ToArray();
            string host = xDnsRecord?.Target;
            string[] addresses = ((host == null) ? Array.Empty<string>() : (from r in source
                                                                            where (r.Type == XDnsType.A || r.Type == XDnsType.AAAA)
                                                                                && r.Name == host
                                                                            select r.Data).ToArray());
            list.Add(new MdnsService(instance, host, xDnsRecord?.Port ?? 0, txt, addresses));
        }

        return list;
    }

    public static async Task<List<MdnsService>> BrowseAsync(
        string serviceType = "_services._dns-sd._udp.local",
        int durationMs = 3000,
        CancellationToken ct = default(CancellationToken))
    {
        List<MdnsService> services = new List<MdnsService>();
        using UdpClient udp = new UdpClient(AddressFamily.InterNetwork);
        udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
        udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
        await udp
            .SendAsync(
                endPoint: new IPEndPoint(IPAddress.Parse("224.0.0.251"), 5353),
                datagram: BuildQuery(serviceType),
                cancellationToken: ct)
            .ConfigureAwait(continueOnCapturedContext: false);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(durationMs);
        try
        {
            while (!linked.Token.IsCancellationRequested)
            {
                UdpReceiveResult res = await udp.ReceiveAsync(linked.Token).ConfigureAwait(continueOnCapturedContext: false);
                try
                {
                    services.AddRange(ExtractServices(XDns.Parse(res.Buffer)));
                }
                catch
                {
                }
            }
        }
        catch (OperationCanceledException)
        {
        }

        return (from s in services
                group s by s.Instance into g
                select g.First()).ToList();
    }
}
