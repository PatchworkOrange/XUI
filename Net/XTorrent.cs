using System.Security.Cryptography;
using System.Text;

namespace XUI.Net;

public static class XTorrent
{
    public static TorrentInfo Parse(byte[] torrentFileBytes)
    {
        ArgumentNullException.ThrowIfNull(torrentFileBytes, "torrentFileBytes");
        Dictionary<string, object> dictionary = XBencode.DecodeDict(torrentFileBytes, out IReadOnlyDictionary<string, (int, int)> spans);
        if (!(dictionary["info"] is Dictionary<string, object> dictionary2))
        {
            throw new FormatException("Torrent has no 'info' dictionary.");
        }

        if (!spans.TryGetValue("info", out var value))
        {
            throw new FormatException("Could not locate the 'info' bytes for hashing.");
        }

        byte[] infoHash = SHA1.HashData(torrentFileBytes.AsSpan(value.Item1, value.Item2));
        long pieceLength = GetLong(dictionary2, "piece length");
        byte[] array = GetBytes(dictionary2, "pieces") ?? Array.Empty<byte>();
        int pieceCount = array.Length / 20;
        string text = GetString(dictionary2, "name") ?? "untitled";
        List<TorrentFileEntry> list = new List<TorrentFileEntry>();
        long num = 0L;
        bool flag = dictionary2.ContainsKey("length");
        object value2;
        if (flag)
        {
            long num2 = GetLong(dictionary2, "length");
            list.Add(new TorrentFileEntry(text, num2));
            num = num2;
        }
        else if (dictionary2.TryGetValue("files", out value2) && value2 is List<object> list2)
        {
            foreach (object item2 in list2)
            {
                if (!(item2 is Dictionary<string, object> dictionary3))
                {
                    continue;
                }

                long num3 = GetLong(dictionary3, "length");
                List<string> list3 = new List<string> { text };
                if (dictionary3.TryGetValue("path", out var value3) && value3 is List<object> list4)
                {
                    foreach (object item3 in list4)
                    {
                        if (item3 is byte[] bytes)
                        {
                            list3.Add(Encoding.UTF8.GetString(bytes));
                        }
                    }
                }

                list.Add(new TorrentFileEntry(string.Join('/', list3), num3));
                num += num3;
            }
        }

        List<string> list5 = new List<string>();
        string text2 = GetString(dictionary, "announce");
        if (text2 != null && text2.Length > 0)
        {
            list5.Add(text2);
        }

        if (dictionary.TryGetValue("announce-list", out var value4) && value4 is List<object> list6)
        {
            foreach (object item4 in list6)
            {
                if (!(item4 is List<object> list7))
                {
                    continue;
                }

                foreach (object item5 in list7)
                {
                    if (item5 is byte[] bytes2)
                    {
                        string item = Encoding.UTF8.GetString(bytes2);
                        if (!list5.Contains(item))
                        {
                            list5.Add(item);
                        }
                    }
                }
            }
        }

        long? num4 = ((dictionary.TryGetValue("creation date", out var value5) && value5 is long value6)
            ? new long?(value6)
            : ((long?)null));
        TorrentInfo torrentInfo = new TorrentInfo
        {
            Name = text,
            Comment = GetString(dictionary, "comment"),
            CreatedBy = GetString(dictionary, "created by")
        };
        DateTimeOffset? creationDate;
        if (num4.HasValue)
        {
            long valueOrDefault = num4.GetValueOrDefault();
            creationDate = DateTimeOffset.FromUnixTimeSeconds(valueOrDefault);
        }
        else
        {
            creationDate = null;
        }

        torrentInfo.CreationDate = creationDate;
        torrentInfo.Announce = text2;
        torrentInfo.Trackers = list5;
        torrentInfo.PieceLength = pieceLength;
        torrentInfo.PieceCount = pieceCount;
        torrentInfo.Files = list;
        torrentInfo.TotalLength = num;
        torrentInfo.IsSingleFile = flag;
        torrentInfo.InfoHash = infoHash;
        return torrentInfo;
    }

    public static TorrentInfo ParseFile(string path)
    {
        return Parse(File.ReadAllBytes(path));
    }

    public static MagnetLink ParseMagnet(string magnet)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(magnet, "magnet");
        int num = magnet.IndexOf('?');
        string text = ((num >= 0) ? magnet.Substring(num + 1) : magnet);
        string infoHashHex = null;
        byte[] hash = null;
        string displayName = null;
        long? length = null;
        List<string> list = new List<string>();
        string[] array = text.Split('&', StringSplitOptions.RemoveEmptyEntries);
        foreach (string text2 in array)
        {
            int num2 = text2.IndexOf('=');
            if (num2 < 0)
            {
                continue;
            }

            string text3 = text2.Substring(0, num2);
            string text4 = Uri.UnescapeDataString(text2.Substring(num2 + 1).Replace('+', ' '));
            switch (text3)
            {
                case "xt":
                    if (text4.StartsWith("urn:btih:", StringComparison.OrdinalIgnoreCase))
                    {
                        infoHashHex = NormalizeBtih(text4.Substring("urn:btih:".Length), out hash);
                    }

                    break;
                case "dn":
                    displayName = text4;
                    break;
                case "tr":
                    list.Add(text4);
                    break;
                case "xl":
                    {
                        if (long.TryParse(text4, out var result))
                        {
                            length = result;
                        }

                        break;
                    }
            }
        }

        return new MagnetLink
        {
            InfoHashHex = infoHashHex,
            InfoHash = hash,
            DisplayName = displayName,
            Trackers = list,
            Length = length
        };
    }

    public static byte[] BuildTorrent(string filePath, string? announce = null, long pieceLength = 262144L)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath, "filePath");
        byte[] array = File.ReadAllBytes(filePath);
        List<byte> list = new List<byte>();
        for (long num = 0L; num < array.Length; num += pieceLength)
        {
            int length = (int)Math.Min(pieceLength, array.Length - num);
            list.AddRange(SHA1.HashData(array.AsSpan((int)num, length)));
        }

        if (array.Length == 0)
        {
            list.AddRange(SHA1.HashData(ReadOnlySpan<byte>.Empty));
        }

        Dictionary<string, object> value = new Dictionary<string, object>
        {
            ["name"] = Path.GetFileName(filePath),
            ["piece length"] = pieceLength,
            ["pieces"] = list.ToArray(),
            ["length"] = (long)array.Length
        };
        Dictionary<string, object> dictionary = new Dictionary<string, object>
        {
            ["info"] = value,
            ["created by"] = "XUI.Net",
            ["creation date"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };
        if (announce != null && announce.Length > 0)
        {
            dictionary["announce"] = announce;
        }

        return XBencode.Encode(dictionary);
    }

    public static string HumanSize(long bytes)
    {
        string[] array = new string[6] { "B", "KB", "MB", "GB", "TB", "PB" };
        double num = bytes;
        int num2 = 0;
        while (num >= 1024.0 && num2 < array.Length - 1)
        {
            num /= 1024.0;
            num2++;
        }

        return (num2 == 0) ? $"{bytes} B" : $"{num:0.##} {array[num2]}";
    }

    private static string? NormalizeBtih(string raw, out byte[]? hash)
    {
        hash = null;
        raw = raw.Trim();
        if (raw.Length == 40 && raw.All(Uri.IsHexDigit))
        {
            hash = Convert.FromHexString(raw);
            return raw.ToLowerInvariant();
        }

        if (raw.Length == 32)
        {
            try
            {
                hash = Base32Decode(raw);
                return Convert.ToHexString(hash).ToLowerInvariant();
            }
            catch
            {
                return raw;
            }
        }

        return raw;
    }

    private static byte[] Base32Decode(string s)
    {
        s = s.TrimEnd('=').ToUpperInvariant();
        int num = 0;
        int num2 = 0;
        List<byte> list = new List<byte>(s.Length * 5 / 8);
        string text = s;
        foreach (char value in text)
        {
            int num3 = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".IndexOf(value);
            if (num3 < 0)
            {
                throw new FormatException("Invalid base32 character.");
            }

            num2 = (num2 << 5) | num3;
            num += 5;
            if (num >= 8)
            {
                list.Add((byte)((num2 >> num - 8) & 0xFF));
                num -= 8;
            }
        }

        return list.ToArray();
    }

    private static string? GetString(Dictionary<string, object?> d, string key)
    {
        object value;
        return (d.TryGetValue(key, out value) && value is byte[] bytes) ? Encoding.UTF8.GetString(bytes) : null;
    }

    private static byte[]? GetBytes(Dictionary<string, object?> d, string key)
    {
        object value;
        return (d.TryGetValue(key, out value) && value is byte[] array) ? array : null;
    }

    private static long GetLong(Dictionary<string, object?> d, string key)
    {
        object value;
        return (d.TryGetValue(key, out value) && value is long num) ? num : 0;
    }
}
