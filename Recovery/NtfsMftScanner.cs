namespace XUI.Recovery;

/// <summary>
/// Scans the NTFS Master File Table for file records (live and deleted), resolving
/// parent folders into paths and exposing lazy content streams from resident data
/// or non-resident runlists.
/// </summary>
public static class NtfsMftScanner
{
    private const ulong IndexMask = 0x0000FFFFFFFFFFFFUL;

    /// <summary>
    /// Scans all MFT records. The <paramref name="volume"/> reader must outlive the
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
        var boot = NtfsBoot.Parse(volume.ReadExactly(0, 512));
        ulong mftByteOffset = boot.MftLcn * boot.ClusterSize;
        byte[] record0 = volume.ReadExactly(mftByteOffset, boot.RecordSize);
        var mftEntry = ParseRecord(record0, 0, boot.BytesPerSector)
            ?? throw new InvalidDataException("Cannot parse $MFT record 0.");
        if (mftEntry.Runs == null)
        {
            throw new InvalidDataException("$MFT has no non-resident $DATA runlist.");
        }

        var mftSegments = NtfsRunList.ToSegments(mftEntry.Runs, boot.ClusterSize);
        ulong mftLength = mftEntry.DataSize;
        using var mftStream = new RunListStream(volume, mftSegments, mftLength);
        int totalRecords = (int)(mftLength / (ulong)boot.RecordSize);

        var results = new List<RecoveredFile>();
        var pendingParents = new List<ulong>();
        var dirMap = new Dictionary<int, (string Name, ulong Parent)>();

        const int blockRecords = 256;
        byte[] block = new byte[boot.RecordSize * blockRecords];
        int recordIndex = 0;
        try
        {
            while (recordIndex < totalRecords)
            {
                ct.ThrowIfCancellationRequested();
                int want = Math.Min(blockRecords, totalRecords - recordIndex);
                int wantBytes = want * boot.RecordSize;
                int read = 0;
                while (read < wantBytes)
                {
                    int n = mftStream.Read(block, read, wantBytes - read);
                    if (n <= 0)
                    {
                        break;
                    }

                    read += n;
                }

                if (read < boot.RecordSize)
                {
                    break;
                }

                for (int i = 0; i < want; i++)
                {
                    int idx = recordIndex + i;
                    var slice = block.AsSpan(i * boot.RecordSize, boot.RecordSize);
                    var entry = ParseRecord(slice, idx, boot.BytesPerSector);
                    if (entry == null || entry.FileName == null)
                    {
                        continue;
                    }

                    if (entry.BaseRecordIndex != 0)
                    {
                        continue;          // extension record
                    }

                    if (idx < 16)
                    {
                        continue;                             // $MFT, $MFTMirr, $LogFile, ...
                    }

                    if (entry.FileName.StartsWith('$'))
                    {
                        continue;       // system files
                    }

                    if (entry.IsDirectory)
                    {
                        dirMap[idx] = (entry.FileName, entry.ParentIndex);
                    }

                    var segments = entry.Runs != null
                        ? NtfsRunList.ToSegments(entry.Runs, boot.ClusterSize)
                        : null;
                    byte[]? resident = entry.ResidentData;
                    ulong dataSize = entry.DataSize;
                    Func<Stream?>? opener = null;
                    if (!entry.IsDirectory)
                    {
                        if (resident != null)
                        {
                            byte[] copy = resident;
                            opener = () => new MemoryStream(copy, writable: false);
                        }
                        else if (segments != null)
                        {
                            opener = () => new RunListStream(volume, segments, dataSize);
                        }
                    }

                    results.Add(new RecoveredFile
                    {
                        Name = entry.FileName,
                        Size = entry.IsDirectory ? 0 : (long)dataSize,
                        IsDirectory = entry.IsDirectory,
                        Deleted = !entry.InUse,
                        Modified = entry.Modified,
                        Source = $"NTFS MFT record {idx}",
                        OpenContent = opener,
                    });
                    pendingParents.Add(entry.ParentIndex);
                }

                recordIndex += want;
                progress?.Report((recordIndex, totalRecords));
            }
        }
        catch (OperationCanceledException)
        {
            // Partial results are returned below.
        }

        ResolvePaths(results, pendingParents, dirMap);
        return results;
    }

    private static void ResolvePaths(
        List<RecoveredFile> results, List<ulong> pendingParents,
        Dictionary<int, (string Name, ulong Parent)> dirMap)
    {
        var cache = new Dictionary<int, string?> { [5] = "\\" }; // root directory

        string? ResolveDir(int index, int depth = 0)
        {
            if (cache.TryGetValue(index, out var cached))
            {
                return cached;
            }

            if (depth > 64 || !dirMap.TryGetValue(index, out var info))
            {
                return cache[index] = null;
            }

            string? parent = ResolveDir((int)(info.Parent & IndexMask), depth + 1);
            string? path = parent == null
                ? "\\" + info.Name
                : parent.TrimEnd('\\') + "\\" + info.Name;
            return cache[index] = path;
        }

        for (int i = 0; i < results.Count; i++)
        {
            ulong parent = pendingParents[i];
            results[i].ParentPath = parent == 5
                ? "\\"
                : ResolveDir((int)(parent & IndexMask));
        }
    }

    // ---------------------------------------------------------------- record parsing

    /// <summary>
    /// Parses one MFT record. Returns null for non-FILE records, torn records (USA
    /// fixup mismatch), or records without a usable name. Internal extension records
    /// are returned with <see cref="NtfsEntry.BaseRecordIndex"/> != 0 for the caller to skip.
    /// </summary>
    public static NtfsEntry? ParseRecord(ReadOnlySpan<byte> recordBytes, int recordIndex, int bytesPerSector)
    {
        if (recordBytes.Length < 48)
        {
            return null;
        }

        if (recordBytes[0] != (byte)'F' || recordBytes[1] != (byte)'I' ||
            recordBytes[2] != (byte)'L' || recordBytes[3] != (byte)'E')
        {
            return null;
        }

        byte[] rec = recordBytes.ToArray();
        // Apply Update Sequence Array fixup.
        int usaOfs = BitConverter.ToUInt16(rec, 4);
        int usaCount = BitConverter.ToUInt16(rec, 6);
        if (usaOfs + usaCount * 2 > rec.Length || usaCount < 1)
        {
            return null;
        }

        ushort sequence = BitConverter.ToUInt16(rec, usaOfs);
        for (int i = 1; i < usaCount; i++)
        {
            int pos = i * bytesPerSector - 2;
            if (pos < 0 || pos + 2 > rec.Length)
            {
                return null;
            }

            ushort stored = BitConverter.ToUInt16(rec, pos);
            if (stored != sequence)
            {
                return null; // torn / stale record
            }

            rec[pos] = rec[usaOfs + i * 2];
            rec[pos + 1] = rec[usaOfs + i * 2 + 1];
        }

        int firstAttr = BitConverter.ToUInt16(rec, 20);
        ushort flags = BitConverter.ToUInt16(rec, 22);
        ulong baseRef = BitConverter.ToUInt64(rec, 32);
        bool inUse = (flags & 1) != 0;
        bool isDir = (flags & 2) != 0;

        string? bestName = null;
        int bestRank = int.MaxValue;
        ulong parentIndex = 0;
        DateTime modified = DateTime.MinValue;
        byte[]? residentData = null;
        List<(long, ulong)>? runs = null;
        ulong dataSize = 0;

        int off = firstAttr;
        while (off + 16 <= rec.Length)
        {
            uint type = BitConverter.ToUInt32(rec, off);
            if (type == 0xFFFFFFFF)
            {
                break;
            }

            int attrLen = BitConverter.ToInt32(rec, off + 4);
            if (attrLen < 16 || off + attrLen > rec.Length)
            {
                break;
            }

            byte nonResident = rec[off + 8];
            int nameLen = rec[off + 9];
            // int nameOff = BitConverter.ToUInt16(rec, off + 10);

            if (type == 0x10 && nonResident == 0) // $STANDARD_INFORMATION
            {
                int valueLen = BitConverter.ToInt32(rec, off + 16);
                int valueOff = BitConverter.ToUInt16(rec, off + 20);
                if (valueOff + 8 <= attrLen && valueLen >= 16)
                {
                    modified = FileTime(BitConverter.ToInt64(rec, off + valueOff + 8));
                }
            }
            else if (type == 0x30 && nonResident == 0) // $FILE_NAME
            {
                int valueLen = BitConverter.ToInt32(rec, off + 16);
                int valueOff = BitConverter.ToUInt16(rec, off + 20);
                if (valueOff + 66 <= attrLen && valueLen >= 66)
                {
                    int v = off + valueOff;
                    ulong parentRef = BitConverter.ToUInt64(rec, v);
                    int fnLen = rec[v + 64];
                    int ns = rec[v + 65];
                    if (v + 66 + fnLen * 2 <= off + attrLen)
                    {
                        string name = System.Text.Encoding.Unicode.GetString(rec, v + 66, fnLen * 2);
                        int rank = ns switch
                        {
                            1 or 3 => 0,
                            0 => 1,
                            _ => 2
                        };
                        if (rank < bestRank || (rank == bestRank && bestName != null && name.Length > bestName.Length))
                        {
                            bestRank = rank;
                            bestName = name;
                            parentIndex = parentRef & IndexMask;
                        }

                        DateTime fnModified = FileTime(BitConverter.ToInt64(rec, v + 16));
                        if (fnModified != DateTime.MinValue)
                        {
                            modified = fnModified;
                        }
                    }
                }
            }
            else if (type == 0x80 && nameLen == 0) // unnamed $DATA
            {
                if (nonResident == 0)
                {
                    int valueLen = BitConverter.ToInt32(rec, off + 16);
                    int valueOff = BitConverter.ToUInt16(rec, off + 20);
                    if (valueOff + valueLen <= attrLen)
                    {
                        residentData = rec.AsSpan(off + valueOff, valueLen).ToArray();
                        dataSize = (ulong)valueLen;
                    }
                }
                else
                {
                    int runlistOff = BitConverter.ToUInt16(rec, off + 32);
                    ulong realSize = BitConverter.ToUInt64(rec, off + 48);
                    if (runlistOff < attrLen)
                    {
                        runs = NtfsRunList.Decode(rec.AsSpan(off, attrLen), runlistOff);
                        dataSize = realSize;
                    }
                }
            }

            off += attrLen;
        }

        return new NtfsEntry(
            recordIndex, inUse, isDir, baseRef & IndexMask,
            bestName, parentIndex, modified, residentData, runs, dataSize);
    }

    private static DateTime FileTime(long fileTime)
    {
        try
        {
            if (fileTime <= 0)
            {
                return DateTime.MinValue;
            }

            return DateTime.FromFileTimeUtc(fileTime).ToLocalTime();
        }
        catch (Exception ex) when (ex is ArgumentOutOfRangeException)
        {
            return DateTime.MinValue;
        }
    }
}
