namespace XUI.PE;

/// <summary>
/// Parsed PE facts: identity, sections, exports and imports.
/// </summary>
public sealed class PeFileInfo
{
    public required string Path
 { get; init; }

    public required byte[] Bytes
 { get; init; }

    public bool Is64Bit
 { get; init; }

    /// <summary>
    /// Machine name ("x64", "x86", "ARM64", …).
    /// </summary>
    public string Machine { get; init; } = "";

    public ulong ImageBase
 { get; init; }

    public ulong EntryPoint
 { get; init; }

    public List<PeSectionInfo> Sections { get; init; } = [];
    public List<PeExportEntry> Exports { get; init; } = [];
    public List<PeImportEntry> Imports { get; init; } = [];

    /// <summary>
    /// Maps a virtual address to a file offset (-1 when unmapped).
    /// </summary>
    public int VaToFileOffset(ulong va)
    {
        ulong rva = va - ImageBase;
        foreach (var s in Sections)
        {
            ulong start = s.VirtualAddress - ImageBase;
            ulong span = Math.Max((ulong)s.VirtualSize, (ulong)s.RawSize);
            if (rva >= start && rva < start + span)
            {
                return s.RawOffset + (int)(rva - start);
            }
        }

        return -1;
    }

    /// <summary>
    /// Maps an RVA to a file offset (-1 when unmapped).
    /// </summary>
    public int RvaToFileOffset(uint rva) => VaToFileOffset(ImageBase + rva);
}
