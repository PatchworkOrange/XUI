namespace XUI.PE;

/// <summary>
/// One data directory entry (index 0..15) from the optional header.
/// </summary>
public sealed record PeDataDirectory(int Index, string Name, uint Rva, uint Size)
{
    public bool Present => Size > 0 && Rva != 0;

    /// <summary>
    /// RVA as hex, or file offset for the certificate directory (index 4).
    /// </summary>
    public string DisplayAddress => Index == 4 ? $"0x{Rva:X} (file off)" : $"0x{Rva:X}";
}
