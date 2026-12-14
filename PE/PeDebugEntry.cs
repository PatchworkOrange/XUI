namespace XUI.PE;

/// <summary>
/// One IMAGE_DEBUG_DIRECTORY entry (CodeView entries carry the PDB path).
/// </summary>
public sealed record PeDebugEntry(
    int Type,
    string TypeName,
    uint TimeDateStamp,
    int SizeOfData,
    uint AddressOfRawData,
    int PointerToRawData,
    string? PdbPath);
