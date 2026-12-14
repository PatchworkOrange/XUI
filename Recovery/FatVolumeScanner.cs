namespace XUI.Recovery;

/// <summary>
/// Scans a FAT12/16/32 volume's directory tree for live and deleted entries,
/// reconstructing long filenames (deleted LFN first characters become '_')
/// and following cluster chains for content recovery.
/// </summary>
public static class FatVolumeScanner
{
    /// <summary>
    /// Scans the volume. The <paramref name="volume"/> reader must outlive the
    /// returned entries' content streams. On cancellation, partial results are returned.
    /// </summary>
    public static async Task<List<RecoveredFile>> ScanAsync(
        IVolumeReader volume,
        IProgress<(int Done, int Total)>? progress = null,
        CancellationToken ct = default)
    {
        try
        {
            return await Task.Run(() => ScanSync(volume, progress, ct), ct).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            return [];
        }
    }

    private static List<RecoveredFile> ScanSync(
        IVolumeReader volume, IProgress<(int Done, int Total)>? progress, CancellationToken ct)
    {
        var boot = FatBoot.Parse(volume.ReadExactly(0, 512));
        ulong fatBytes = (ulong)boot.FatSizeSectors * (ulong)boot.BytesPerSector;
        if (fatBytes > 512UL * 1024 * 1024)
        {
            throw new InvalidDataException("FAT table is implausibly large.");
        }

        byte[] fat = volume.ReadExactly(boot.FatStart, (int)fatBytes);

        var results = new List<RecoveredFile>();
        var visitedClusters = new HashSet<uint>();

        // FAT12/16/32 by cluster count (Microsoft spec thresholds).
        ulong approxClusters = boot.TotalSectors / (ulong)Math.Max(1, boot.SectorsPerCluster);
        int fatType = boot.IsFat32 ? 32 : approxClusters < 4085 ? 12 : 16;

        uint NextCluster(uint cluster)
        {
            switch (fatType)
            {
                case 12:
                    {
                        int idx = (int)cluster * 3 / 2;
                        if (idx + 1 >= fat.Length)
                        {
                            return 0xFFF;
                        }

                        ushort v = BitConverter.ToUInt16(fat, idx);
                        return (cluster & 1) == 0 ? (uint)(v & 0xFFF) : (uint)(v >> 4);
                    }

                case 16:
                    {
                        int i16 = (int)cluster * 2;
                        return i16 + 2 <= fat.Length ? BitConverter.ToUInt16(fat, i16) : (uint)0xFFFF;
                    }

                default:
                    {
                        int i32 = (int)cluster * 4;
                        return i32 + 4 <= fat.Length ? BitConverter.ToUInt32(fat, i32) & 0x0FFFFFFF : 0x0FFFFFFF;
                    }
            }
        }

        bool IsEoc(uint cluster) => fatType switch
        {
            12 => cluster >= 0xFF8,
            16 => cluster >= 0xFFF8,
            _ => cluster >= 0x0FFFFFF8,
        };

        List<uint> Chain(uint start)
        {
            var chain = new List<uint>();
            var seen = new HashSet<uint>();
            uint c = start;
            while (c >= 2 && !IsEoc(c) && seen.Add(c))
            {
                chain.Add(c);
                uint next = NextCluster(c);
                if (next == c || next < 2)
                {
                    break;
                }

                c = next;
            }

            return chain;
        }

        List<(ulong Offset, ulong Length)> ChainSegments(uint start)
        {
            var segments = new List<(ulong, ulong)>();
            foreach (uint c in Chain(start))
            {
                segments.Add((boot.DataStart + (ulong)(c - 2) * boot.ClusterSize, boot.ClusterSize));
            }

            return segments;
        }

        byte[] ReadChainBytes(uint start)
        {
            var parts = new List<byte[]>();
            int total = 0;
            foreach (var (offset, length) in ChainSegments(start))
            {
                byte[] chunk = volume.ReadExactly(offset, (int)length);
                parts.Add(chunk);
                total += chunk.Length;
            }

            var all = new byte[total];
            int pos = 0;
            foreach (var part in parts)
            {
                Array.Copy(part, 0, all, pos, part.Length);
                pos += part.Length;
            }

            return all;
        }

        void Walk(byte[] dirBytes, string path, bool isRoot, string sourceLabel)
        {
            var lfnActive = new Dictionary<int, string>();
            var lfnDeletedOrder = new List<string>();
            bool lfnDeleted = false;

            for (int off = 0; off + 32 <= dirBytes.Length; off += 32)
            {
                if (ct.IsCancellationRequested)
                {
                    return;
                }

                byte first = dirBytes[off];
                if (first == 0x00)
                {
                    break; // no further entries
                }

                byte attr = dirBytes[off + 11];

                if (attr == 0x0F) // LFN entry
                {
                    string chars = ReadLfnChars(dirBytes, off);
                    if (first == 0xE5)
                    {
                        lfnDeleted = true;
                        lfnDeletedOrder.Add(chars);
                    }
                    else
                    {
                        int seq = first & 0x1F;
                        lfnActive[seq] = chars;
                    }

                    continue;
                }

                bool deleted = first == 0xE5;
                string shortName = ShortName(dirBytes.AsSpan(off, 32), deleted);
                string? longName = null;
                if (lfnActive.Count > 0)
                {
                    var sb = new System.Text.StringBuilder();
                    for (int seq = 1; seq <= lfnActive.Count; seq++)
                    {
                        if (lfnActive.TryGetValue(seq, out var part))
                        {
                            sb.Append(part);
                        }
                    }

                    longName = sb.ToString();
                }
                else if (lfnDeletedOrder.Count > 0)
                {
                    // Physical order is last-part first; reverse and blank the lost first char.
                    lfnDeletedOrder.Reverse();
                    string joined = string.Concat(lfnDeletedOrder);
                    longName = joined.Length > 0 ? "_" + joined[1..] : joined;
                }

                lfnActive.Clear();
                lfnDeletedOrder.Clear();
                lfnDeleted = false;

                string name = longName?.TrimEnd('\0', ' ', '\uFFFD') is { Length: > 0 } ln && !IsDotName(shortName, ln)
                    ? ln
                    : shortName;
                if (name is "." or "..")
                {
                    continue;
                }

                if ((attr & 0x08) != 0 && (attr & 0x10) == 0)
                {
                    continue; // volume label
                }

                bool isDir = (attr & 0x10) != 0;
                uint startCluster = (uint)((BitConverter.ToUInt16(dirBytes, off + 20) << 16) | BitConverter.ToUInt16(dirBytes, off + 26));
                long size = BitConverter.ToUInt32(dirBytes, off + 28);
                DateTime modified = DecodeDosDateTime(
                    BitConverter.ToUInt16(dirBytes, off + 16),
                    BitConverter.ToUInt16(dirBytes, off + 14));

                var segments = !isDir && startCluster >= 2 ? ChainSegments(startCluster) : null;
                long fileSize = size;
                Func<Stream?>? opener = null;
                if (!isDir && segments != null)
                {
                    opener = () => new RunListStream(volume, segments, (ulong)Math.Max(0, fileSize));
                }

                results.Add(new RecoveredFile
                {
                    Name = name,
                    ParentPath = path,
                    Size = isDir ? 0 : size,
                    IsDirectory = isDir,
                    Deleted = deleted,
                    Modified = modified,
                    Source = sourceLabel,
                    OpenContent = opener,
                });
                progress?.Report((results.Count, 0));

                if (isDir && startCluster >= 2 && visitedClusters.Add(startCluster))
                {
                    string childPath = (path == "\\" ? "" : path) + "\\" + name;
                    Walk(ReadChainBytes(startCluster), childPath, isRoot: false, $"FAT subdir '{name}'");
                }
            }
        }

        if (boot.IsFat32)
        {
            Walk(ReadChainBytes(boot.RootCluster), "\\", isRoot: true, "FAT32 root directory");
        }
        else
        {
            byte[] rootBytes = volume.ReadExactly(boot.RootDirStart, (int)boot.RootDirSize);
            Walk(rootBytes, "\\", isRoot: true, "FAT root directory");
        }

        return results;
    }

    private static bool IsDotName(string shortName, string longName) =>
        shortName.Length > 0 && shortName[0] == '.';

    private static string ReadLfnChars(byte[] dir, int off)
    {
        var chars = new char[13];
        int n = 0;
        void AddRange(int start, int count)
        {
            for (int i = 0; i < count; i++)
            {
                ushort v = BitConverter.ToUInt16(dir, off + start + i * 2);
                if (v == 0x0000 || v == 0xFFFF)
                {
                    n = 13;
                    return;
                }

                chars[n++] = (char)v;
                if (n >= 13)
                {
                    return;
                }
            }
        }

        AddRange(1, 5);
        if (n < 13)
        {
            AddRange(14, 6);
        }

        if (n < 13)
        {
            AddRange(28, 2);
        }

        return new string(chars, 0, n);
    }

    private static string ShortName(ReadOnlySpan<byte> entry, bool deleted)
    {
        string baseName = System.Text.Encoding.ASCII.GetString(entry[..8]).TrimEnd();
        string ext = System.Text.Encoding.ASCII.GetString(entry[8..11]).TrimEnd();
        if (deleted && baseName.Length > 0)
        {
            baseName = "_" + baseName[1..];
        }

        return ext.Length > 0 ? baseName + "." + ext : baseName;
    }

    private static DateTime DecodeDosDateTime(ushort date, ushort time)
    {
        int day = date & 0x1F;
        int month = (date >> 5) & 0x0F;
        int year = ((date >> 9) & 0x7F) + 1980;
        int hour = (time >> 11) & 0x1F;
        int minute = (time >> 5) & 0x3F;
        int second = (time & 0x1F) * 2;
        try
        {
            if (month < 1 || month > 12 || day < 1 || day > 31)
            {
                return DateTime.MinValue;
            }

            return new DateTime(year, month, day, Math.Min(hour, 23), Math.Min(minute, 59), Math.Min(second, 59));
        }
        catch (ArgumentOutOfRangeException)
        {
            return DateTime.MinValue;
        }
    }
}
