using System.Net;

namespace XUI.NetworkTools;

/// <summary>
/// IPv4 subnet math: network/broadcast/usable range, masks, classful class.
/// </summary>
public static class IpSubnetCalculator
{
    public static SubnetInfo Calculate(string ipText, int prefixLength)
    {
        if (!IPAddress.TryParse(ipText, out var ip) || ip.AddressFamily != System.Net.Sockets.AddressFamily.InterNetwork)
        {
            throw new ArgumentException($"Invalid IPv4 address: '{ipText}'", nameof(ipText));
        }

        if (prefixLength < 0 || prefixLength > 32)
        {
            throw new ArgumentOutOfRangeException(nameof(prefixLength), "Prefix length must be 0–32.");
        }

        uint addr = System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(ip.GetAddressBytes());
        uint mask = prefixLength == 0 ? 0u : 0xFFFFFFFFu << (32 - prefixLength);
        uint network = addr & mask;
        uint broadcast = network | ~mask;

        long total = prefixLength >= 31 ? (1L << (32 - prefixLength)) : 1L << (32 - prefixLength);
        long usable = prefixLength switch
        {
            32 => 1,
            31 => 2,
            _ => total - 2,
        };
        uint first = prefixLength >= 31 ? network : network + 1;
        uint last = prefixLength >= 31 ? broadcast : broadcast - 1;

        string ipClass = ipText.Split('.')[0] switch
        {
            var firstOctet when int.TryParse(firstOctet, out int o) && o < 128 => "A",
            var firstOctet when int.TryParse(firstOctet, out int o) && o < 192 => "B",
            var firstOctet when int.TryParse(firstOctet, out int o) && o < 224 => "C",
            var firstOctet when int.TryParse(firstOctet, out int o) && o < 240 => "D (multicast)",
            _ => "E (experimental)",
        };

        return new SubnetInfo(
            ip.ToString(),
            prefixLength,
            ToIp(mask),
            ToIp(~mask),
            ToIp(network),
            ToIp(broadcast),
            ToIp(first),
            ToIp(last),
            total,
            usable,
            ipClass);
    }

    private static string ToIp(uint hostOrder)
    {
        Span<byte> bytes = stackalloc byte[4];
        System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(bytes, hostOrder);
        return new IPAddress(bytes.ToArray()).ToString();
    }
}
