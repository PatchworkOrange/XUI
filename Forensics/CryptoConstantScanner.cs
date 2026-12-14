using System.Text;

namespace XUI.Forensics;

/// <summary>
/// Hunts for well-known cryptographic constants/tables embedded in binaries:
/// AES S-boxes, SHA-1/SHA-256 initial values and round constants, ChaCha's
/// "expand 32-byte k" sigma, the TEA/XTEA delta, CRC32 polynomial, Blowfish
/// P-array head, and MD5 shift amounts. Patterns are searched in both endian
/// forms where applicable. Hits are indicators, not proof of use.
/// </summary>
public static partial class CryptoConstantScanner
{
    private static byte[] Hex(string hex) => Convert.FromHexString(hex);

    private static byte[] U32sBe(params uint[] values)
    {
        var bytes = new List<byte>();
        foreach (uint v in values)
        {
            bytes.AddRange(BitConverter.GetBytes(v).Reverse());
        }

        return bytes.ToArray();
    }

    private static byte[] U32sLe(params uint[] values)
    {
        var bytes = new List<byte>();
        foreach (uint v in values)
        {
            bytes.AddRange(BitConverter.GetBytes(v));
        }

        return bytes.ToArray();
    }

    private static readonly PatternDef[] Patterns =
    [
        new("AES S-box", Hex("637C777BF26B6FC53001672BFE D7AB76".Replace(" ", ""))),
        new("AES inverse S-box", Hex("52096AD53036A538BF40A39E81F3D7FB")),
        new("SHA-256 K constants (BE)", U32sBe(0x428A2F98, 0x71374491, 0xB5C0FBCF, 0xE9B5DBA5)),
        new("SHA-256 K constants (LE)", U32sLe(0x428A2F98, 0x71374491, 0xB5C0FBCF, 0xE9B5DBA5)),
        new("SHA-256 initial values (BE)", U32sBe(0x6A09E667, 0xBB67AE85, 0x3C6EF372, 0xA54FF53A)),
        new("SHA-1 initial values (BE)", U32sBe(0x67452301, 0xEFCDAB89, 0x98BADCFE)),
        new("SHA-1 initial values (LE)", U32sLe(0x67452301, 0xEFCDAB89, 0x98BADCFE)),
        new("ChaCha sigma \"expand 32-byte k\"", Encoding.ASCII.GetBytes("expand 32-byte k")),
        new("TEA/XTEA delta (BE)", U32sBe(0x9E3779B9)),
        new("TEA/XTEA delta (LE)", U32sLe(0x9E3779B9)),
        new("CRC32 reflected polynomial (LE)", U32sLe(0xEDB88320)),
        new("Blowfish P-array head (BE)", U32sBe(0x243F6A88, 0x85A308D3)),
        new("MD5 shift table (first round)", Hex("070C1116070C1116070C1116070C1116")),
    ];

    public static List<CryptoHit> Scan(byte[] data, int maxHitsPerPattern = 20)
    {
        var hits = new List<CryptoHit>();
        ReadOnlySpan<byte> span = data;
        foreach (var pattern in Patterns)
        {
            int count = 0;
            int at = 0;
            while (count < maxHitsPerPattern && at <= data.Length - pattern.Bytes.Length)
            {
                int found = span[at..].IndexOf(pattern.Bytes);
                if (found < 0)
                {
                    break;
                }

                int absolute = at + found;
                int contextLength = Math.Min(32, data.Length - absolute);
                string context = Convert.ToHexString(data.AsSpan(absolute, contextLength)).ToLowerInvariant();
                hits.Add(new CryptoHit(pattern.Name, absolute, context));
                count++;
                at = absolute + 1;
            }
        }

        hits.Sort((a, b) => a.Offset.CompareTo(b.Offset));
        return hits;
    }
}
