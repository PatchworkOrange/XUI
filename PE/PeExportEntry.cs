namespace XUI.PE;

/// <summary>
/// One exported function/variable from a PE export directory.
/// </summary>
public sealed record PeExportEntry(int Ordinal, string? Name, uint Rva, ulong Va, string? Forwarder)
{
    public bool IsForwarder => Forwarder != null;
    public string DisplayRva => $"0x{Rva:X}";
    public string DisplayVa => $"0x{Va:X}";
}
