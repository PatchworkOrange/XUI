namespace XUI.Recovery;

/// <summary>
/// Decodes NTFS data runs (runlists) into absolute LCN/length pairs.
/// </summary>
public static class NtfsRunList
{
    /// <summary>
    /// Decodes a runlist starting at <paramref name="offset"/>.
    /// Returns absolute (LCN, cluster count) runs.
    /// </summary>
    public static List<(long Lcn, ulong Length)> Decode(ReadOnlySpan<byte> runlist, int offset = 0)
    {
        var runs = new List<(long, ulong)>();
        long lcn = 0;
        int i = offset;
        while (i < runlist.Length)
        {
            byte header = runlist[i++];
            if (header == 0)
            {
                break;
            }

            int lenBytes = header & 0x0F;
            int offBytes = (header >> 4) & 0x0F;
            if (lenBytes == 0 || i + lenBytes + offBytes > runlist.Length)
            {
                break;
            }

            ulong length = 0;
            for (int b = 0; b < lenBytes; b++)
            {
                length |= (ulong)runlist[i + b] << (8 * b);
            }

            i += lenBytes;

            long delta = 0;
            if (offBytes > 0)
            {
                // Sign-extend the little-endian offset field.
                delta = runlist[i + offBytes - 1] >= 0x80
                    ? -1L << (8 * offBytes)
                    : 0;
                for (int b = 0; b < offBytes; b++)
                {
                    delta |= (long)runlist[i + b] << (8 * b);
                }

                i += offBytes;
            }

            lcn += delta;
            runs.Add((lcn, length));
        }

        return runs;
    }

    /// <summary>
    /// Converts decoded runs to byte segments for a given cluster size.
    /// </summary>
    public static List<(ulong Offset, ulong Length)> ToSegments(
        IReadOnlyList<(long Lcn, ulong Length)> runs, ulong clusterSize)
    {
        var segments = new List<(ulong, ulong)>(runs.Count);
        foreach (var (lcn, length) in runs)
        {
            if (lcn < 0)
            {
                continue; // sparse run — treat as hole (skipped)
            }

            segments.Add(((ulong)lcn * clusterSize, length * clusterSize));
        }

        return segments;
    }
}
