using System.Net;
using System.Net.Sockets;

namespace XUI.Net;

public static class XNetScan
{
    private static readonly Dictionary<string, string> Oui = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["000569"] = "VMware",
        ["000C29"] = "VMware",
        ["005056"] = "VMware",
        ["001C14"] = "VMware",
        ["0003FF"] = "Microsoft",
        ["00155D"] = "Microsoft (Hyper-V)",
        ["F01FAF"] = "Dell",
        ["001A11"] = "Google",
        ["3C5AB4"] = "Google",
        ["DCA632"] = "Raspberry Pi",
        ["B827EB"] = "Raspberry Pi",
        ["E45F01"] = "Raspberry Pi",
        ["001451"] = "Apple",
        ["0017F2"] = "Apple",
        ["A4B197"] = "Apple",
        ["F0D1A9"] = "Apple",
        ["001124"] = "Apple",
        ["0050F2"] = "Microsoft",
        ["0018DE"] = "Intel",
        ["00AA00"] = "Intel",
        ["001B21"] = "Intel",
        ["3497F6"] = "ASUSTek",
        ["000C6E"] = "ASUSTek",
        ["001D7E"] = "Cisco-Linksys",
        ["0021D8"] = "Cisco",
        ["00249B"] = "Action Star / Netgear",
        ["002275"] = "Belkin",
        ["08002B"] = "DEC",
        ["525400"] = "QEMU/KVM",
        ["0016CB"] = "Apple"
    };

    public static string? MacVendor(string mac)
    {
        if (string.IsNullOrWhiteSpace(mac))
        {
            return null;
        }

        string text = mac.Replace(":", "").Replace("-", "").Replace(".", "")
            .Replace(" ", "");
        if (text.Length < 6)
        {
            return null;
        }

        string value;
        return Oui.TryGetValue(text.Substring(0, 6), out value) ? value : null;
    }

    public static IEnumerable<IPAddress> EnumerateHosts(string cidr)
    {
        XSubnet subnet = XNet.ParseCidr(cidr) ?? throw new FormatException("Invalid CIDR '" + cidr + "'.");
        if (subnet.FirstHost == null || subnet.LastHost == null)
        {
            yield return subnet.Network;
            yield break;
        }

        byte[] cur = subnet.FirstHost.GetAddressBytes();
        byte[] last = subnet.LastHost.GetAddressBytes();
        while (true)
        {
            yield return new IPAddress(cur);
            if (((ReadOnlySpan<byte>)cur.AsSpan()).SequenceEqual((ReadOnlySpan<byte>)last))
            {
                break;
            }

            Increment(cur);
        }
    }

    public static async Task<List<XLiveHost>> SweepAsync(
        string cidr,
        int timeoutMs = 600,
        int maxParallel = 128,
        bool resolveNames = false,
        IProgress<IPAddress>? progress = null,
        CancellationToken ct = default(CancellationToken))
    {
        XSubnet subnet = XNet.ParseCidr(cidr) ?? throw new FormatException("Invalid CIDR '" + cidr + "'.");
        if (subnet.PrefixLength < 16 && subnet.Network.AddressFamily == AddressFamily.InterNetwork)
        {
            throw new ArgumentException("Refusing to sweep a block larger than /16 — narrow the range.");
        }

        SemaphoreSlim gate = new SemaphoreSlim(Math.Max(1, maxParallel));
        try
        {
            List<Task<XLiveHost?>> tasks = new List<Task<XLiveHost>>();
            foreach (IPAddress ip in EnumerateHosts(cidr))
            {
                await gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
                tasks.Add(ProbeAsync(ip));
            }

            List<XLiveHost> found = (await Task.WhenAll(tasks).ConfigureAwait(continueOnCapturedContext: false))
                .OfType<XLiveHost>()
                .ToList();
            found.Sort((XLiveHost a, XLiveHost b) => Compare(a.Address, b.Address));
            return found;
        }
        finally
        {
            if (gate != null)
            {
                ((IDisposable)gate).Dispose();
            }
        }

        async Task<XLiveHost?> ProbeAsync(IPAddress iPAddress)
        {
            try
            {
                progress?.Report(iPAddress);
                XPingResult reply = await XNet
                    .PingAsync(iPAddress.ToString(), timeoutMs, 128, ct)
                    .ConfigureAwait(continueOnCapturedContext: false);
                if (!reply.Success)
                {
                    return null;
                }

                string text = ((!resolveNames)
                    ? null
                    : (await XNet.ReverseLookupAsync(iPAddress, ct).ConfigureAwait(continueOnCapturedContext: false)));
                string name = text;
                return new XLiveHost(iPAddress, reply.RoundtripMs, name);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return null;
            }
            finally
            {
                gate.Release();
            }
        }
    }

    private static void Increment(byte[] b)
    {
        int num = b.Length - 1;
        while (num >= 0 && ++b[num] == 0)
        {
            num--;
        }
    }

    private static int Compare(IPAddress a, IPAddress b)
    {
        byte[] addressBytes = a.GetAddressBytes();
        byte[] addressBytes2 = b.GetAddressBytes();
        for (int i = 0; i < Math.Min(addressBytes.Length, addressBytes2.Length); i++)
        {
            int num = addressBytes[i].CompareTo(addressBytes2[i]);
            if (num != 0)
            {
                return num;
            }
        }

        return addressBytes.Length.CompareTo(addressBytes2.Length);
    }
}
