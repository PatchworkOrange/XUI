using System.Net;
using System.Net.Sockets;
using System.Text;

namespace XUI.Net;

public static class XSsdp
{
    public const string MulticastAddress = "239.255.255.250";

    public const int MulticastPort = 1900;

    public static string BuildMSearch(string searchTarget = "ssdp:all", int mx = 2)
    {
        return "M-SEARCH * HTTP/1.1\r\n" + $"HOST: {"239.255.255.250"}:{1900}\r\n" + "MAN: \"ssdp:discover\"\r\n" + $"MX: {mx}\r\n" + "ST: " + searchTarget + "\r\n\r\n";
    }

    public static Dictionary<string, string> ParseHeaders(string response)
    {
        Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string[] array = response.Split('\n');
        foreach (string text in array)
        {
            string text2 = text.TrimEnd('\r');
            int num = text2.IndexOf(':');
            if (num > 0)
            {
                dictionary[text2.Substring(0, num).Trim()] = text2.Substring(num + 1).Trim();
            }
        }

        return dictionary;
    }

    public static async Task<List<SsdpResponse>> DiscoverAsync(
        string searchTarget = "ssdp:all",
        int durationMs = 3000,
        CancellationToken ct = default(CancellationToken))
    {
        List<SsdpResponse> found = new List<SsdpResponse>();
        HashSet<string> seen = new HashSet<string>();
        using UdpClient udp = new UdpClient(AddressFamily.InterNetwork);
        udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, optionValue: true);
        udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
        IPEndPoint target = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900);
        byte[] payload = Encoding.ASCII.GetBytes(BuildMSearch(searchTarget));
        await udp.SendAsync(payload, target, ct).ConfigureAwait(continueOnCapturedContext: false);
        using CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(ct);
        linked.CancelAfter(durationMs);
        try
        {
            while (!linked.Token.IsCancellationRequested)
            {
                UdpReceiveResult res = await udp.ReceiveAsync(linked.Token).ConfigureAwait(continueOnCapturedContext: false);
                Dictionary<string, string> headers = ParseHeaders(Encoding.UTF8.GetString(res.Buffer));
                string key = headers.GetValueOrDefault("USN", res.RemoteEndPoint.ToString());
                if (seen.Add(key))
                {
                    found.Add(new SsdpResponse(
                        headers.GetValueOrDefault("LOCATION"),
                        headers.GetValueOrDefault("SERVER"),
                        headers.GetValueOrDefault("ST"),
                        headers.GetValueOrDefault("USN"),
                        headers,
                        res.RemoteEndPoint.Address));
                }
            }
        }
        catch (OperationCanceledException)
        {
        }

        return found;
    }
}
