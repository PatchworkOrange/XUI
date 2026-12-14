namespace XUI.PE;

/// <summary>
/// Deep PE facts beyond <see cref="PeFileInfo"/>: DOS/COFF/optional header fields,
/// data directories, detailed sections (flags + entropy), overlay/certificate,
/// Rich header, debug directory (incl. PDB paths), TLS callbacks, relocations,
/// resources, delay-load imports and load-config highlights. Produced by
/// <see cref="PeDeepParser"/> tolerantly — malformed files yield partial data
/// rather than exceptions.
/// </summary>
public sealed class PeDeepInfo
{
    public int Elfanew
 { get; init; }

    // COFF header
    public ushort MachineRaw
 { get; init; }

    public int NumberOfSections
 { get; init; }

    public uint TimeDateStamp
 { get; init; }

    public DateTimeOffset? CoffTimestampUtc
 { get; init; }

    public uint PointerToSymbolTable
 { get; init; }

    public uint NumberOfSymbols
 { get; init; }

    public ushort SizeOfOptionalHeader
 { get; init; }

    public ushort CharacteristicsRaw
 { get; init; }

    public List<string> Characteristics { get; init; } = [];

    // Optional header
    public ushort Magic
 { get; init; }

    public string MagicName => Magic switch
    {
        0x10B => "PE32",
        0x20B => "PE32+",
        0x107 => "ROM",
        _ => $"0x{Magic:X}"
    };

    public byte MajorLinkerVersion
 { get; init; }

    public byte MinorLinkerVersion
 { get; init; }

    public uint SizeOfCode
 { get; init; }

    public uint SizeOfInitializedData
 { get; init; }

    public uint SizeOfUninitializedData
 { get; init; }

    public uint AddressOfEntryPoint
 { get; init; }

    public uint BaseOfCode
 { get; init; }

    public uint BaseOfData
 { get; init; }

    public uint SectionAlignment
 { get; init; }

    public uint FileAlignment
 { get; init; }

    public ushort MajorOperatingSystemVersion
 { get; init; }

    public ushort MinorOperatingSystemVersion
 { get; init; }

    public ushort MajorImageVersion
 { get; init; }

    public ushort MinorImageVersion
 { get; init; }

    public ushort MajorSubsystemVersion
 { get; init; }

    public ushort MinorSubsystemVersion
 { get; init; }

    public uint Win32VersionValue
 { get; init; }

    public uint SizeOfImage
 { get; init; }

    public uint SizeOfHeaders
 { get; init; }

    public uint CheckSum
 { get; init; }

    public ushort SubsystemRaw
 { get; init; }

    public string Subsystem { get; init; } = "";

    public ushort DllCharacteristicsRaw
 { get; init; }

    public List<string> DllCharacteristics { get; init; } = [];

    public ulong SizeOfStackReserve
 { get; init; }

    public ulong SizeOfStackCommit
 { get; init; }

    public ulong SizeOfHeapReserve
 { get; init; }

    public ulong SizeOfHeapCommit
 { get; init; }

    public uint LoaderFlags
 { get; init; }

    public uint NumberOfRvaAndSizes
 { get; init; }

    // Parsed structures
    public List<PeDataDirectory> Directories { get; init; } = [];

    public List<PeSectionDetail> SectionDetails { get; init; } = [];

    public long OverlayOffset { get; init; } = -1;

    public long OverlaySize
 { get; init; }

    public long CertificateOffset { get; init; } = -1;

    public long CertificateSize
 { get; init; }

    public ushort CertificateType
 { get; init; }

    public bool RichHeaderPresent
 { get; init; }

    public uint RichChecksum
 { get; init; }

    public List<string> RichEntries { get; init; } = [];

    /// <summary>
    /// File offset of the (still XOR-encoded) Rich block start ("DanS"), -1 when absent.
    /// </summary>
    public long RichOffset { get; init; } = -1;

    public long RichLength
 { get; init; }

    public List<PeDebugEntry> DebugEntries { get; init; } = [];
    public List<ulong> TlsCallbacks { get; init; } = [];

    public int RelocationBlocks
 { get; init; }

    public int RelocationEntries
 { get; init; }

    public List<PeResourceSummary> Resources { get; init; } = [];
    public List<string> DelayImportDlls { get; init; } = [];

    public bool HasLoadConfig
 { get; init; }

    public ulong LoadConfigSecurityCookie
 { get; init; }

    public ulong LoadConfigSeHandlerCount
 { get; init; }

    public uint LoadConfigGuardFlags
 { get; init; }

    public bool IsManaged
 { get; init; }

    public PeDataDirectory? Directory(int index) =>
        Directories.FirstOrDefault(d => d.Index == index);
}
