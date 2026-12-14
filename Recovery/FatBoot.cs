namespace XUI.Recovery;

/// <summary>
/// Parsed FAT12/16/32 boot sector geometry.
/// </summary>
public sealed record FatBoot(
    int BytesPerSector,
    int SectorsPerCluster,
    int ReservedSectors,
    int NumFats,
    int RootEntryCount,
    int FatSizeSectors,
    uint TotalSectors,
    uint RootCluster,
    bool IsFat32)
{
    public ulong ClusterSize => (ulong)BytesPerSector * (ulong)SectorsPerCluster;
    public ulong FatStart => (ulong)ReservedSectors * (ulong)BytesPerSector;
    public ulong RootDirStart => FatStart + (ulong)NumFats * (ulong)FatSizeSectors * (ulong)BytesPerSector;
    public ulong RootDirSize => IsFat32 ? 0 : (ulong)RootEntryCount * 32UL;
    public ulong DataStart => RootDirStart + RootDirSize;

    /// <summary>
    /// Parses at least the first 512 bytes of a FAT volume.
    /// </summary>
    /// <exception cref="InvalidDataException">Not a plausible FAT boot sector.</exception>
    public static FatBoot Parse(ReadOnlySpan<byte> sector)
    {
        if (sector.Length < 512)
        {
            throw new InvalidDataException("Boot sector too small.");
        }

        int bps = BitConverter.ToUInt16(sector[11..]);
        int spc = sector[13];
        int reserved = BitConverter.ToUInt16(sector[14..]);
        int nfats = sector[16];
        int rootEntries = BitConverter.ToUInt16(sector[17..]);
        uint total16 = BitConverter.ToUInt16(sector[19..]);
        int fatSize16 = BitConverter.ToUInt16(sector[22..]);
        uint total32 = BitConverter.ToUInt32(sector[32..]);
        int fatSize32 = (int)BitConverter.ToUInt32(sector[36..]);
        uint rootCluster = BitConverter.ToUInt32(sector[44..]);
        bool isFat32 = rootEntries == 0;
        int fatSize = fatSize16 != 0 ? fatSize16 : fatSize32;

        if (bps is not (512 or 1024 or 2048 or 4096) || spc == 0 || reserved == 0 || nfats == 0 || fatSize == 0)
        {
            throw new InvalidDataException("Boot sector is not a valid FAT12/16/32 volume.");
        }

        return new FatBoot(
            bps, spc, reserved, nfats, rootEntries, fatSize,
            total16 != 0 ? total16 : total32, rootCluster, isFat32);
    }
}
