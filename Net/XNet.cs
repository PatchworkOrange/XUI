using System.Diagnostics;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Numerics;
using System.Text;

namespace XUI.Net;

public static class XNet
{
    public static readonly int[] CommonPorts = new int[66]
    {
        20, 21, 22, 23, 25, 53, 67, 68, 69, 80,
        110, 111, 123, 135, 137, 138, 139, 143, 161, 162,
        179, 389, 443, 445, 465, 514, 515, 587, 631, 636,
        873, 989, 990, 993, 995, 1080, 1194, 1433, 1521, 1723,
        2049, 2082, 2083, 2375, 2376, 3000, 3306, 3389, 5060, 5432,
        5672, 5900, 5985, 5986, 6379, 7070, 8000, 8080, 8086, 8443,
        8888, 9000, 9090, 9200, 11211, 27017
    };

    private static readonly Dictionary<int, string> WellKnown = new Dictionary<int, string>
    {
        [20] = "ftp-data",
        [21] = "ftp",
        [22] = "ssh",
        [23] = "telnet",
        [25] = "smtp",
        [53] = "dns",
        [67] = "dhcp",
        [68] = "dhcp",
        [69] = "tftp",
        [80] = "http",
        [110] = "pop3",
        [111] = "rpcbind",
        [123] = "ntp",
        [135] = "msrpc",
        [137] = "netbios-ns",
        [138] = "netbios-dgm",
        [139] = "netbios-ssn",
        [143] = "imap",
        [161] = "snmp",
        [162] = "snmptrap",
        [179] = "bgp",
        [389] = "ldap",
        [443] = "https",
        [445] = "smb",
        [465] = "smtps",
        [514] = "syslog",
        [515] = "printer",
        [587] = "submission",
        [631] = "ipp",
        [636] = "ldaps",
        [873] = "rsync",
        [989] = "ftps-data",
        [990] = "ftps",
        [993] = "imaps",
        [995] = "pop3s",
        [1080] = "socks",
        [1194] = "openvpn",
        [1433] = "mssql",
        [1521] = "oracle",
        [1723] = "pptp",
        [2049] = "nfs",
        [2375] = "docker",
        [2376] = "docker-tls",
        [3306] = "mysql",
        [3389] = "rdp",
        [5060] = "sip",
        [5432] = "postgres",
        [5672] = "amqp",
        [5900] = "vnc",
        [5985] = "winrm",
        [5986] = "winrm-tls",
        [6379] = "redis",
        [8080] = "http-alt",
        [8443] = "https-alt",
        [9200] = "elasticsearch",
        [11211] = "memcached",
        [27017] = "mongodb"
    };

    public static string? ServiceName(int port)
    {
        string value;
        return WellKnown.TryGetValue(port, out value) ? value : null;
    }

    public static async Task<XPingResult> PingAsync(
        string host,
        int timeoutMs = 2000,
        int ttl = 128,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
        try
        {
            using Ping ping = new Ping();
            PingOptions opts = new PingOptions(ttl, dontFragment: true);
            byte[] payload = Encoding.ASCII.GetBytes("XUI-ping-payload-0001");
            PingReply reply = await ping
                .SendPingAsync(host, timeoutMs, payload, opts)
                .WaitAsync(ct)
                .ConfigureAwait(continueOnCapturedContext: false);
            return new XPingResult(
                reply.Status == IPStatus.Success,
                reply.Status,
                reply.Address,
                reply.RoundtripTime,
                reply.Options?.Ttl ?? 0);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (PingException)
        {
            return XPingResult.Fail();
        }
        catch (SocketException)
        {
            return XPingResult.Fail(IPStatus.BadDestination);
        }
    }

    public static XPingResult Ping(string host, int timeoutMs = 2000, int ttl = 128)
    {
        return PingAsync(host, timeoutMs, ttl).GetAwaiter().GetResult();
    }

    public static async Task<IReadOnlyList<XPingResult>> PingManyAsync(
        string host,
        int count = 4,
        int timeoutMs = 2000,
        int intervalMs = 1000,
        CancellationToken ct = default(CancellationToken))
    {
        List<XPingResult> results = new List<XPingResult>(count);
        for (int i = 0; i < count; i++)
        {
            List<XPingResult> list = results;
            list.Add(await PingAsync(host, timeoutMs, 128, ct).ConfigureAwait(continueOnCapturedContext: false));
            if (i < count - 1)
            {
                await Task.Delay(intervalMs, ct).ConfigureAwait(continueOnCapturedContext: false);
            }
        }

        return results;
    }

    public static async Task<IPAddress[]> ResolveAsync(string host, CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
        return await Dns.GetHostAddressesAsync(host, ct).ConfigureAwait(continueOnCapturedContext: false);
    }

    public static IPAddress[] Resolve(string host)
    {
        return Dns.GetHostAddresses(host);
    }

    public static async Task<string?> ReverseLookupAsync(IPAddress address, CancellationToken ct = default(CancellationToken))
    {
        ArgumentNullException.ThrowIfNull(address, "address");
        try
        {
            IPHostEntry entry = await Dns.GetHostEntryAsync(address.ToString(), ct).ConfigureAwait(continueOnCapturedContext: false);
            return string.IsNullOrEmpty(entry.HostName) ? null : entry.HostName;
        }
        catch (SocketException)
        {
            return null;
        }
    }

    public static Task<string?> ReverseLookupAsync(string ip, CancellationToken ct = default(CancellationToken))
    {
        return ReverseLookupAsync(IPAddress.Parse(ip), ct);
    }

    public static async Task<bool> IsPortOpenAsync(
        string host,
        int port,
        int timeoutMs = 1500,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(port, "port");
        using TcpClient client = new TcpClient();
        using CancellationTokenSource timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(timeoutMs);
        try
        {
            await client.ConnectAsync(host, port, timeout.Token).ConfigureAwait(continueOnCapturedContext: false);
            return client.Connected;
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            return false;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    public static async Task<List<XPortResult>> ScanPortsAsync(
        string host,
        IEnumerable<int> ports,
        int timeoutMs = 1000,
        int maxParallel = 128,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
        SemaphoreSlim gate = new SemaphoreSlim(Math.Max(1, maxParallel));
        try
        {
            List<Task<XPortResult>> tasks = new List<Task<XPortResult>>();
            foreach (int port in ports)
            {
                await gate.WaitAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
                tasks.Add(ProbeAsync(port));
            }

            List<XPortResult> list = new List<XPortResult>(await Task.WhenAll(tasks).ConfigureAwait(continueOnCapturedContext: false));
            list.Sort((XPortResult a, XPortResult b) => a.Port.CompareTo(b.Port));
            return list;
        }
        finally
        {
            if (gate != null)
            {
                ((IDisposable)gate).Dispose();
            }
        }

        async Task<XPortResult> ProbeAsync(int port2)
        {
            try
            {
                return new XPortResult(
                    port2,
                    await IsPortOpenAsync(host, port2, timeoutMs, ct).ConfigureAwait(continueOnCapturedContext: false),
                    ServiceName(port2));
            }
            finally
            {
                gate.Release();
            }
        }
    }

    public static Task<List<XPortResult>> ScanRangeAsync(
        string host,
        int startPort,
        int endPort,
        int timeoutMs = 1000,
        int maxParallel = 128,
        CancellationToken ct = default(CancellationToken))
    {
        if (startPort > endPort)
        {
            int num = endPort;
            endPort = startPort;
            startPort = num;
        }

        startPort = Math.Clamp(startPort, 1, 65535);
        endPort = Math.Clamp(endPort, 1, 65535);
        return ScanPortsAsync(host, Range(startPort, endPort), timeoutMs, maxParallel, ct);
        static IEnumerable<int> Range(int a, int b)
        {
            for (int p = a; p <= b; p++)
            {
                yield return p;
            }
        }
    }

    public static async Task<List<XPortResult>> ScanCommonAsync(
        string host,
        int timeoutMs = 1000,
        CancellationToken ct = default(CancellationToken))
    {
        return (await ScanPortsAsync(
            host,
            CommonPorts,
            timeoutMs,
            128,
            ct).ConfigureAwait(continueOnCapturedContext: false)).FindAll((XPortResult p) => p.Open);
    }

    public static async Task<List<XTraceHop>> TracerouteAsync(
        string host,
        int maxHops = 30,
        int timeoutMs = 3000,
        bool resolveNames = true,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host, "host");
        List<XTraceHop> hops = new List<XTraceHop>();
        byte[] payload = Encoding.ASCII.GetBytes("XUI-trace");
        using Ping ping = new Ping();
        for (int ttl = 1; ttl <= maxHops; ttl++)
        {
            ct.ThrowIfCancellationRequested();
            PingOptions opts = new PingOptions(ttl, dontFragment: true);
            PingReply reply;
            try
            {
                reply = await ping
                    .SendPingAsync(host, timeoutMs, payload, opts)
                    .WaitAsync(ct)
                    .ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (PingException)
            {
                hops.Add(new XTraceHop(ttl, null, null, 0L, IPStatus.Unknown));
                continue;
            }

            IPAddress addr = reply.Address;
            string name = null;
            if (resolveNames && addr != null && !addr.Equals(IPAddress.Any))
            {
                name = await ReverseLookupAsync(addr, ct).ConfigureAwait(continueOnCapturedContext: false);
            }

            hops.Add(new XTraceHop(ttl, addr, name, reply.RoundtripTime, reply.Status));
            if (reply.Status == IPStatus.Success)
            {
                break;
            }
        }

        return hops;
    }

    public static IPAddress[] GetLocalIPAddresses()
    {
        List<IPAddress> list = new List<IPAddress>();
        NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
        foreach (NetworkInterface networkInterface in allNetworkInterfaces)
        {
            if (networkInterface.OperationalStatus != OperationalStatus.Up
                || networkInterface.NetworkInterfaceType == NetworkInterfaceType.Loopback)
            {
                continue;
            }

            foreach (UnicastIPAddressInformation unicastAddress in networkInterface.GetIPProperties().UnicastAddresses)
            {
                if (!IPAddress.IsLoopback(unicastAddress.Address))
                {
                    list.Add(unicastAddress.Address);
                }
            }
        }

        return list.ToArray();
    }

    public static IPAddress? GetPrimaryLocalIP()
    {
        try
        {
            using Socket socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
            socket.Connect("8.8.8.8", 65530);
            return (socket.LocalEndPoint as IPEndPoint)?.Address;
        }
        catch (SocketException)
        {
            return Array.Find(GetLocalIPAddresses(), (IPAddress a) => a.AddressFamily == AddressFamily.InterNetwork);
        }
    }

    public static async Task<IPAddress?> GetPublicIPAsync(int timeoutMs = 5000, CancellationToken ct = default(CancellationToken))
    {
        string[] services = new string[3] { "https://api.ipify.org", "https://ifconfig.me/ip", "https://icanhazip.com" };
        using HttpClient http = new HttpClient
        {
            Timeout = TimeSpan.FromMilliseconds(timeoutMs)
        };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("XUI/1.0");
        string[] array = services;
        foreach (string url in array)
        {
            try
            {
                string text = (await http.GetStringAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false)).Trim();
                if (IPAddress.TryParse(text, out IPAddress ip))
                {
                    return ip;
                }

                ip = null;
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
            }
        }

        return null;
    }

    public static List<XInterfaceInfo> GetInterfaces()
    {
        List<XInterfaceInfo> list = new List<XInterfaceInfo>();
        NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
        foreach (NetworkInterface networkInterface in allNetworkInterfaces)
        {
            IPInterfaceProperties iPProperties = networkInterface.GetIPProperties();
            List<IPAddress> list2 = new List<IPAddress>();
            List<IPAddress> list3 = new List<IPAddress>();
            foreach (UnicastIPAddressInformation unicastAddress in iPProperties.UnicastAddresses)
            {
                ((unicastAddress.Address.AddressFamily == AddressFamily.InterNetwork) ? list2 : list3).Add(unicastAddress.Address);
            }

            List<IPAddress> list4 = new List<IPAddress>();
            foreach (GatewayIPAddressInformation gatewayAddress in iPProperties.GatewayAddresses)
            {
                list4.Add(gatewayAddress.Address);
            }

            List<IPAddress> list5 = new List<IPAddress>();
            foreach (IPAddress dnsAddress in iPProperties.DnsAddresses)
            {
                list5.Add(dnsAddress);
            }

            list.Add(new XInterfaceInfo(
                networkInterface.Name,
                networkInterface.Description,
                networkInterface.NetworkInterfaceType,
                networkInterface.OperationalStatus,
                FormatMac(networkInterface.GetPhysicalAddress()),
                (networkInterface.OperationalStatus == OperationalStatus.Up) ? SafeSpeed(networkInterface) : 0,
                list2,
                list3,
                list4,
                list5));
        }

        return list;
        static long SafeSpeed(NetworkInterface ni)
        {
            try
            {
                return ni.Speed;
            }
            catch
            {
                return 0L;
            }
        }
    }

    public static PhysicalAddress[] GetMacAddresses()
    {
        List<PhysicalAddress> list = new List<PhysicalAddress>();
        NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
        foreach (NetworkInterface networkInterface in allNetworkInterfaces)
        {
            PhysicalAddress physicalAddress = networkInterface.GetPhysicalAddress();
            if (physicalAddress.GetAddressBytes().Length != 0)
            {
                list.Add(physicalAddress);
            }
        }

        return list.ToArray();
    }

    public static string FormatMac(PhysicalAddress mac)
    {
        byte[] addressBytes = mac.GetAddressBytes();
        return (addressBytes.Length == 0) ? string.Empty : string.Join(':', Array.ConvertAll(addressBytes, (byte x) => x.ToString("X2")));
    }

    public static async Task<XHttpResult> GetHttpStatusAsync(
        string url,
        int timeoutMs = 10000,
        bool headOnly = true,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(url, "url");
        Stopwatch sw = Stopwatch.StartNew();
        try
        {
            using HttpClient http = new HttpClient
            {
                Timeout = TimeSpan.FromMilliseconds(timeoutMs)
            };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("XUI/1.0");
            using HttpRequestMessage req = new HttpRequestMessage(headOnly ? HttpMethod.Head : HttpMethod.Get, url);
            using HttpResponseMessage resp = await http
                .SendAsync(req, HttpCompletionOption.ResponseHeadersRead, ct)
                .ConfigureAwait(continueOnCapturedContext: false);
            sw.Stop();
            return new XHttpResult(
                Server: (resp.Headers.Server.Count > 0) ? resp.Headers.Server.ToString() : null,
                Success: resp.IsSuccessStatusCode,
                StatusCode: (int)resp.StatusCode,
                ReasonPhrase: resp.ReasonPhrase,
                ElapsedMs: sw.ElapsedMilliseconds,
                Error: null);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex2)
        {
            Exception ex3 = ex2;
            sw.Stop();
            return new XHttpResult(Success: false, 0, null, sw.ElapsedMilliseconds, null, ex3.Message);
        }
    }

    public static bool IsValidIP(string s)
    {
        IPAddress address;
        return IPAddress.TryParse(s, out address);
    }

    public static bool IsIPv4(string s)
    {
        IPAddress address;
        return IPAddress.TryParse(s, out address) && address.AddressFamily == AddressFamily.InterNetwork;
    }

    public static bool IsIPv6(string s)
    {
        IPAddress address;
        return IPAddress.TryParse(s, out address) && address.AddressFamily == AddressFamily.InterNetworkV6;
    }

    public static XSubnet? ParseCidr(string cidr)
    {
        if (string.IsNullOrWhiteSpace(cidr))
        {
            return null;
        }

        int num = cidr.IndexOf('/');
        if (num < 0)
        {
            return null;
        }

        if (!IPAddress.TryParse(cidr.Substring(0, num).Trim(), out IPAddress address))
        {
            return null;
        }

        if (!int.TryParse(cidr.Substring(num + 1).Trim(), out var result))
        {
            return null;
        }

        int num2 = ((address.AddressFamily == AddressFamily.InterNetwork) ? 32 : 128);
        if (result < 0 || result > num2)
        {
            return null;
        }

        return CalculateSubnet(address, result);
    }

    public static XSubnet CalculateSubnet(IPAddress address, int prefix)
    {
        ArgumentNullException.ThrowIfNull(address, "address");
        byte[] addressBytes = address.GetAddressBytes();
        int num = addressBytes.Length * 8;
        ArgumentOutOfRangeException.ThrowIfNegative(prefix, "prefix");
        ArgumentOutOfRangeException.ThrowIfGreaterThan(prefix, num, "prefix");
        byte[] array = new byte[addressBytes.Length];
        for (int i = 0; i < prefix; i++)
        {
            array[i / 8] |= (byte)(128 >> i % 8);
        }

        byte[] array2 = new byte[addressBytes.Length];
        byte[] array3 = new byte[addressBytes.Length];
        for (int j = 0; j < addressBytes.Length; j++)
        {
            array2[j] = (byte)(addressBytes[j] & array[j]);
            array3[j] = (byte)(array2[j] | (byte)(~array[j]));
        }

        bool flag = addressBytes.Length == 4;
        int num2 = num - prefix;
        BigInteger bigInteger = BigInteger.One << num2;
        BigInteger usableHosts;
        if (flag)
        {
            usableHosts = ((num2 >= 2) ? (bigInteger - 2) : ((BigInteger)((num2 != 1) ? 1 : 2)));
        }
        else
        {
            usableHosts = bigInteger;
        }

        IPAddress network = new IPAddress(array2);
        IPAddress iPAddress = (flag ? new IPAddress(array3) : null);
        IPAddress netmask = new IPAddress(array);
        IPAddress firstHost = null;
        IPAddress lastHost = null;
        if (flag && num2 >= 2)
        {
            firstHost = new IPAddress(Increment(array2));
            lastHost = new IPAddress(Decrement(array3));
        }

        return new XSubnet(network, flag ? iPAddress : null, netmask, firstHost, lastHost, prefix, usableHosts, bigInteger);
    }

    public static bool IsInSubnet(IPAddress address, string cidr)
    {
        ArgumentNullException.ThrowIfNull(address, "address");
        int num = cidr.IndexOf('/');
        if (num < 0 || !IPAddress.TryParse(cidr.Substring(0, num).Trim(), out IPAddress address2))
        {
            return false;
        }

        if (!int.TryParse(cidr.Substring(num + 1).Trim(), out var result))
        {
            return false;
        }

        if (address.AddressFamily != address2.AddressFamily)
        {
            return false;
        }

        byte[] addressBytes = address.GetAddressBytes();
        byte[] addressBytes2 = address2.GetAddressBytes();
        if (addressBytes.Length != addressBytes2.Length || result < 0 || result > addressBytes.Length * 8)
        {
            return false;
        }

        int num2 = result / 8;
        int num3 = result % 8;
        for (int i = 0; i < num2; i++)
        {
            if (addressBytes[i] != addressBytes2[i])
            {
                return false;
            }
        }

        if (num3 == 0)
        {
            return true;
        }

        int num4 = (255 << 8 - num3) & 0xFF;
        return (addressBytes[num2] & num4) == (addressBytes2[num2] & num4);
    }

    public static async Task SendWakeOnLanAsync(string mac, int port = 9, CancellationToken ct = default(CancellationToken))
    {
        byte[] target = ParseMac(mac);
        byte[] magic = new byte[102];
        for (int i = 0; i < 6; i++)
        {
            magic[i] = byte.MaxValue;
        }

        for (int j = 0; j < 16; j++)
        {
            Buffer.BlockCopy(target, 0, magic, 6 + j * 6, 6);
        }

        using UdpClient udp = new UdpClient
        {
            EnableBroadcast = true
        };
        await udp
            .SendAsync(endPoint: new IPEndPoint(IPAddress.Broadcast, port), datagram: magic, bytes: magic.Length)
            .WaitAsync(ct)
            .ConfigureAwait(continueOnCapturedContext: false);
    }

    public static void SendWakeOnLan(string mac, int port = 9)
    {
        SendWakeOnLanAsync(mac, port).GetAwaiter().GetResult();
    }

    public static byte[] ParseMac(string mac)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(mac, "mac");
        string text = mac.Replace(":", "").Replace("-", "").Replace(".", "")
            .Replace(" ", "");
        if (text.Length != 12)
        {
            throw new FormatException("'" + mac + "' is not a 48-bit MAC address.");
        }

        byte[] array = new byte[6];
        for (int i = 0; i < 6; i++)
        {
            array[i] = Convert.ToByte(text.Substring(i * 2, 2), 16);
        }

        return array;
    }

    private static byte[] Increment(byte[] bytes)
    {
        byte[] array = (byte[])bytes.Clone();
        int num = array.Length - 1;
        while (num >= 0 && ++array[num] == 0)
        {
            num--;
        }

        return array;
    }

    private static byte[] Decrement(byte[] bytes)
    {
        byte[] array = (byte[])bytes.Clone();
        int num = array.Length - 1;
        while (num >= 0 && array[num]-- == 0)
        {
            num--;
        }

        return array;
    }
}
