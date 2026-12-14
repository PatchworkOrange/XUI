using System.Globalization;
using System.Text.RegularExpressions;

namespace XUI.PE;

/// <summary>
/// Loader and matcher for entry-point packer signature files in two dialects:
/// PE-bear SIG.txt (name / bitness / spaced hex with "??") and PEiD userdb
/// ([Name] blocks with "signature = E8????…" continuous hex, '?' nibble
/// wildcards). Matching is done at a caller-supplied offset (the entry point).
/// </summary>
public sealed class PeSignatureDatabase
{
    private readonly List<PeSignature> _signatures = [];

    public IReadOnlyList<PeSignature> Signatures => _signatures;
    public int Count => _signatures.Count;

    public static PeSignatureDatabase Parse(string text)
    {
        var db = new PeSignatureDatabase();
        if (Regex.IsMatch(text, @"^\s*signature\s*=", RegexOptions.Multiline | RegexOptions.IgnoreCase))
        {
            db.ParsePeid(text);
        }
        else
        {
            db.ParseBear(text);
        }

        return db;
    }

    public static PeSignatureDatabase LoadFile(string path) => Parse(File.ReadAllText(path));

    /// <summary>
    /// Names of signatures whose pattern matches the bytes at <paramref name="offset"/>.
    /// </summary>
    public List<string> MatchAt(ReadOnlySpan<byte> data, int offset, bool is64Bit)
    {
        var matches = new List<string>();
        if (offset < 0 || offset >= data.Length)
        {
            return matches;
        }

        foreach (var sig in _signatures)
        {
            if (sig.Bitness == 64 && !is64Bit)
            {
                continue;
            }

            if (sig.Bitness == 32 && is64Bit)
            {
                continue;
            }

            if (offset + sig.Pattern.Length > data.Length)
            {
                continue;
            }

            bool ok = true;
            for (int j = 0; j < sig.Pattern.Length; j++)
            {
                byte? expected = sig.Pattern[j];
                if (!expected.HasValue)
                {
                    continue;
                }

                byte actual = data[offset + j];
                if (sig.PatternMasks != null && j < sig.PatternMasks.Length)
                {
                    byte mask = sig.PatternMasks[j];
                    if ((actual & mask) != (expected.Value & mask))
                    {
                        ok = false;
                        break;
                    }
                }
                else if (actual != expected.Value)
                {
                    ok = false;
                    break;
                }
            }

            if (ok)
            {
                matches.Add(sig.Name);
            }
        }

        return matches;
    }

    // ---------------------------------------------------------------- PEiD userdb

    private void ParsePeid(string text)
    {
        string? currentName = null;
        foreach (string rawLine in text.Replace("\r\n", "\n").Split('\n'))
        {
            string line = rawLine.Trim();
            if (line.StartsWith('[') && line.EndsWith(']') && line.Length > 2)
            {
                currentName = line[1..^1].Trim();
                continue;
            }

            if (currentName == null)
            {
                continue;
            }

            var m = Regex.Match(line, @"^signature\s*=\s*(\S+)", RegexOptions.IgnoreCase);
            if (!m.Success)
            {
                continue;
            }

            string hex = Regex.Replace(m.Groups[1].Value, @"\s+", "");
            var pattern = new List<byte?>();
            var masks = new List<byte>();
            for (int i = 0; i + 1 < hex.Length; i += 2)
            {
                byte value = 0;
                byte mask = 0;
                if (IsHex(hex[i]))
                {
                    value |= (byte)(HexVal(hex[i]) << 4);
                    mask |= 0xF0;
                }

                if (IsHex(hex[i + 1]))
                {
                    value |= (byte)HexVal(hex[i + 1]);
                    mask |= 0x0F;
                }

                pattern.Add(mask == 0 ? null : value);
                masks.Add(mask);
            }

            if (pattern.Count > 0)
            {
                _signatures.Add(new PeSignature(currentName, 0, pattern.ToArray(), masks.ToArray()));
            }
        }
    }

    // ---------------------------------------------------------------- PE-bear SIG.txt

    private void ParseBear(string text)
    {
        string[] lines = text.Replace("\r\n", "\n").Split('\n');
        int i = 0;
        while (i < lines.Length)
        {
            while (i < lines.Length && string.IsNullOrWhiteSpace(lines[i]))
            {
                i++;
            }

            if (i >= lines.Length)
            {
                break;
            }

            string name = lines[i++].Trim();
            int bitness = 0;
            if (i < lines.Length && int.TryParse(lines[i].Trim(), out int bits) && bits is 0 or 16 or 32 or 64)
            {
                bitness = bits == 16 ? 32 : bits;
                i++;
            }

            var pattern = new List<byte?>();
            while (i < lines.Length && !string.IsNullOrWhiteSpace(lines[i]))
            {
                foreach (string token in lines[i].Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
                {
                    AddToken(pattern, token);
                }

                i++;
            }

            if (pattern.Count > 0)
            {
                _signatures.Add(new PeSignature(name, bitness, pattern.ToArray()));
            }
        }
    }

    private static void AddToken(List<byte?> pattern, string token)
    {
        if (token == "??" || token == "?")
        {
            pattern.Add(null);
            return;
        }

        if (token.Length == 2 && byte.TryParse(token, NumberStyles.HexNumber, null, out byte b))
        {
            pattern.Add(b);
            return;
        }

        if (token.Length > 2 && token.Length % 2 == 0 && token.All(Uri.IsHexDigit))
        {
            for (int k = 0; k < token.Length; k += 2)
            {
                if (byte.TryParse(token.AsSpan(k, 2), NumberStyles.HexNumber, null, out byte bb))
                {
                    pattern.Add(bb);
                }
            }
        }
    }

    private static bool IsHex(char c) => Uri.IsHexDigit(c);

    private static int HexVal(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        >= 'a' and <= 'f' => c - 'a' + 10,
        >= 'A' and <= 'F' => c - 'A' + 10,
        _ => 0,
    };
}
