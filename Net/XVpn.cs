using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.Text;

namespace XUI.Net;

public static class XVpn
{
    public static WireGuardConfig ParseWireGuard(string text)
    {
        WireGuardInterface wireGuardInterface = new WireGuardInterface();
        List<WireGuardPeer> list = new List<WireGuardPeer>();
        string text2 = "";
        Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        List<Dictionary<string, string>> list2 = new List<Dictionary<string, string>>();
        Dictionary<string, string> dictionary2 = null;
        string[] array = text.Split('\n');
        foreach (string text3 in array)
        {
            string text4 = text3.Trim();
            if (text4.Length == 0)
            {
                continue;
            }

            char c = text4[0];
            if (c == '#' || c == ';')
            {
                continue;
            }

            if (text4.StartsWith('[') && text4.EndsWith(']'))
            {
                string text5 = text4;
                text2 = text5.Substring(1, text5.Length - 1 - 1).Trim().ToLowerInvariant();
                if (text2 == "peer")
                {
                    dictionary2 = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    list2.Add(dictionary2);
                }
                else
                {
                    dictionary2 = dictionary;
                }
            }
            else
            {
                int num = text4.IndexOf('=');
                if (num >= 0 && dictionary2 != null)
                {
                    string key = text4.Substring(0, num).Trim();
                    string value = text4.Substring(num + 1).Trim();
                    dictionary2[key] = value;
                }
            }
        }

        wireGuardInterface = new WireGuardInterface
        {
            PrivateKey = dictionary.GetValueOrDefault("PrivateKey"),
            Address = SplitCsv(dictionary.GetValueOrDefault("Address")),
            Dns = SplitCsv(dictionary.GetValueOrDefault("DNS")),
            ListenPort = ParseIntOrNull(dictionary.GetValueOrDefault("ListenPort")),
            Mtu = ParseIntOrNull(dictionary.GetValueOrDefault("MTU"))
        };
        foreach (Dictionary<string, string> item in list2)
        {
            list.Add(new WireGuardPeer
            {
                PublicKey = item.GetValueOrDefault("PublicKey"),
                PresharedKey = item.GetValueOrDefault("PresharedKey"),
                Endpoint = item.GetValueOrDefault("Endpoint"),
                AllowedIPs = SplitCsv(item.GetValueOrDefault("AllowedIPs")),
                PersistentKeepalive = ParseIntOrNull(item.GetValueOrDefault("PersistentKeepalive"))
            });
        }

        return new WireGuardConfig(wireGuardInterface, list);
    }

    public static string WriteWireGuard(WireGuardConfig cfg)
    {
        StringBuilder stringBuilder = new StringBuilder();
        stringBuilder.AppendLine("[Interface]");
        string privateKey = cfg.Interface.PrivateKey;
        if (privateKey != null)
        {
            StringBuilder stringBuilder2 = stringBuilder;
            StringBuilder stringBuilder3 = stringBuilder2;
            StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                13,
                1,
                stringBuilder2);
            handler.AppendLiteral("PrivateKey = ");
            handler.AppendFormatted(privateKey);
            stringBuilder3.AppendLine(ref handler);
        }

        if (cfg.Interface.Address.Count > 0)
        {
            StringBuilder stringBuilder2 = stringBuilder;
            StringBuilder stringBuilder4 = stringBuilder2;
            StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                10,
                1,
                stringBuilder2);
            handler.AppendLiteral("Address = ");
            handler.AppendFormatted(string.Join(", ", cfg.Interface.Address));
            stringBuilder4.AppendLine(ref handler);
        }

        if (cfg.Interface.Dns.Count > 0)
        {
            StringBuilder stringBuilder2 = stringBuilder;
            StringBuilder stringBuilder5 = stringBuilder2;
            StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(6, 1, stringBuilder2);
            handler.AppendLiteral("DNS = ");
            handler.AppendFormatted(string.Join(", ", cfg.Interface.Dns));
            stringBuilder5.AppendLine(ref handler);
        }

        int? listenPort = cfg.Interface.ListenPort;
        if (listenPort.HasValue)
        {
            int valueOrDefault = listenPort.GetValueOrDefault();
            if (true)
            {
                StringBuilder stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder6 = stringBuilder2;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                    13,
                    1,
                    stringBuilder2);
                handler.AppendLiteral("ListenPort = ");
                handler.AppendFormatted(valueOrDefault);
                stringBuilder6.AppendLine(ref handler);
            }
        }

        listenPort = cfg.Interface.Mtu;
        if (listenPort.HasValue)
        {
            int valueOrDefault2 = listenPort.GetValueOrDefault();
            if (true)
            {
                StringBuilder stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder7 = stringBuilder2;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                    6,
                    1,
                    stringBuilder2);
                handler.AppendLiteral("MTU = ");
                handler.AppendFormatted(valueOrDefault2);
                stringBuilder7.AppendLine(ref handler);
            }
        }

        foreach (WireGuardPeer peer in cfg.Peers)
        {
            stringBuilder.AppendLine().AppendLine("[Peer]");
            string publicKey = peer.PublicKey;
            if (publicKey != null)
            {
                StringBuilder stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder8 = stringBuilder2;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                    12,
                    1,
                    stringBuilder2);
                handler.AppendLiteral("PublicKey = ");
                handler.AppendFormatted(publicKey);
                stringBuilder8.AppendLine(ref handler);
            }

            string presharedKey = peer.PresharedKey;
            if (presharedKey != null)
            {
                StringBuilder stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder9 = stringBuilder2;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                    15,
                    1,
                    stringBuilder2);
                handler.AppendLiteral("PresharedKey = ");
                handler.AppendFormatted(presharedKey);
                stringBuilder9.AppendLine(ref handler);
            }

            string endpoint = peer.Endpoint;
            if (endpoint != null)
            {
                StringBuilder stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder10 = stringBuilder2;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                    11,
                    1,
                    stringBuilder2);
                handler.AppendLiteral("Endpoint = ");
                handler.AppendFormatted(endpoint);
                stringBuilder10.AppendLine(ref handler);
            }

            if (peer.AllowedIPs.Count > 0)
            {
                StringBuilder stringBuilder2 = stringBuilder;
                StringBuilder stringBuilder11 = stringBuilder2;
                StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                    13,
                    1,
                    stringBuilder2);
                handler.AppendLiteral("AllowedIPs = ");
                handler.AppendFormatted(string.Join(", ", peer.AllowedIPs));
                stringBuilder11.AppendLine(ref handler);
            }

            listenPort = peer.PersistentKeepalive;
            if (listenPort.HasValue)
            {
                int valueOrDefault3 = listenPort.GetValueOrDefault();
                if (true)
                {
                    StringBuilder stringBuilder2 = stringBuilder;
                    StringBuilder stringBuilder12 = stringBuilder2;
                    StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(
                        22,
                        1,
                        stringBuilder2);
                    handler.AppendLiteral("PersistentKeepalive = ");
                    handler.AppendFormatted(valueOrDefault3);
                    stringBuilder12.AppendLine(ref handler);
                }
            }
        }

        return stringBuilder.ToString();
    }

    public static string GenerateWireGuardPrivateKey()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(32);
        bytes[0] &= 248;
        bytes[31] &= 127;
        bytes[31] |= 64;
        return Convert.ToBase64String(bytes);
    }

    public static Dictionary<string, string> ParseOpenVpn(string text)
    {
        Dictionary<string, string> dictionary = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        List<string> list = new List<string>();
        string text2 = null;
        StringBuilder stringBuilder = new StringBuilder();
        string[] array = text.Split('\n');
        foreach (string text3 in array)
        {
            string text4 = text3.TrimEnd('\r');
            string text5 = text4.Trim();
            if (text2 != null)
            {
                if (text5.Equals("</" + text2 + ">", StringComparison.OrdinalIgnoreCase))
                {
                    dictionary[text2] = stringBuilder.ToString().Trim();
                    text2 = null;
                    stringBuilder.Clear();
                }
                else
                {
                    stringBuilder.AppendLine(text4);
                }
            }
            else
            {
                if (text5.Length == 0)
                {
                    continue;
                }

                char c = text5[0];
                if (c == '#' || c == ';')
                {
                    continue;
                }

                if (text5.StartsWith('<') && text5.EndsWith('>') && !text5.StartsWith("</"))
                {
                    string text6 = text5;
                    text2 = text6.Substring(1, text6.Length - 1 - 1);
                    continue;
                }

                int num = text5.IndexOf(' ');
                string text7 = ((num < 0) ? text5 : text5.Substring(0, num));
                string text8 = ((num < 0) ? "" : text5.Substring(num + 1));
                if (text7.Equals("remote", StringComparison.OrdinalIgnoreCase))
                {
                    list.Add(text8);
                }

                dictionary[text7] = text8;
            }
        }

        if (list.Count > 0)
        {
            dictionary["__remotes"] = string.Join("\n", list);
        }

        return dictionary;
    }

    public static List<XVpnAdapter> DetectAdapters()
    {
        List<XVpnAdapter> list = new List<XVpnAdapter>();
        NetworkInterface[] allNetworkInterfaces = NetworkInterface.GetAllNetworkInterfaces();
        foreach (NetworkInterface networkInterface in allNetworkInterfaces)
        {
            string text = (networkInterface.Name + " " + networkInterface.Description).ToLowerInvariant();
            string text2;
            if (text.Contains("wireguard") || text.Contains("wintun"))
            {
                text2 = "WireGuard";
            }
            else if (text.Contains("openvpn") || text.Contains("tap-windows") || text.Contains("tap0"))
            {
                text2 = "OpenVPN/TAP";
            }
            else if (text.Contains("tun"))
            {
                text2 = "TUN";
            }
            else if (networkInterface.NetworkInterfaceType == NetworkInterfaceType.Ppp)
            {
                text2 = "PPP/VPN";
            }
            else
            {
                text2 = (text.Contains("vpn") ? "VPN" : null);
            }

            if (text2 != null)
            {
                list.Add(new XVpnAdapter(
                    networkInterface.Name,
                    networkInterface.Description,
                    networkInterface.OperationalStatus == OperationalStatus.Up,
                    networkInterface.NetworkInterfaceType,
                    text2));
            }
        }

        return list;
    }

    public static bool IsAnyVpnUp()
    {
        return DetectAdapters().Any((XVpnAdapter a) => a.IsUp);
    }

    private static List<string> SplitCsv(string? s)
    {
        return string.IsNullOrWhiteSpace(s)
            ? new List<string>()
            : s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
    }

    private static int? ParseIntOrNull(string? s)
    {
        int result;
        return int.TryParse(s, out result) ? new int?(result) : ((int?)null);
    }
}
