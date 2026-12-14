namespace XUI.Recovery;

/// <summary>
/// Parsed NTFS boot sector geometry.
/// </summary>
public sealed record NtfsBoot(
    int BytesPerSector,
    ulong ClusterSize,
    ulong TotalSectors,
    ulong MftLcn,
    int RecordSize)
{
    /// <summary>
    /// Parses at least the first 512 bytes of an NTFS volume.
    /// </summary>
    /// <exception cref="InvalidDataException">Not an NTFS boot sector.</exception>
    public static NtfsBoot Parse(ReadOnlySpan<byte> sector)
    {
        if (sector.Length < 512)
        {
            throw new InvalidDataException("Boot sector too small.");
        }

        string oem = System.Text.Encoding.ASCII.GetString(sector[3..11]);
        if (oem != "NTFS    ")
        {
            throw new InvalidDataException($"Not an NTFS volume (OEM '{oem.Trim()}').");
        }

        int bytesPerSector = BitConverter.ToUInt16(sector[11..]);
        sbyte sectorsPerClusterSigned = (sbyte)sector[13];
        ulong clusterSize = sectorsPerClusterSigned < 0
            ? 1UL << (-sectorsPerClusterSigned)
            : (ulong)(byte)sectorsPerClusterSigned * (ulong)bytesPerSector;
        ulong totalSectors = BitConverter.ToUInt64(sector[40..]);
        ulong mftLcn = BitConverter.ToUInt64(sector[48..]);
        sbyte recordSizeSigned = (sbyte)sector[64];
        ulong recordSize = recordSizeSigned < 0
            ? 1UL << (-recordSizeSigned)
            : (ulong)(byte)recordSizeSigned * clusterSize;
        if (bytesPerSector == 0 || clusterSize == 0 || recordSize == 0 || recordSize > int.MaxValue)
        {
            throw new InvalidDataException("NTFS boot sector geometry is invalid.");
        }

        return new NtfsBoot(bytesPerSector, clusterSize, totalSectors, mftLcn, (int)recordSize);
    }
}
