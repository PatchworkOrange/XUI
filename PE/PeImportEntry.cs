namespace XUI.PE;

/// <summary>
/// One imported function (IAT slot) from a PE import directory.
/// </summary>
public sealed record PeImportEntry(string Dll, string? Name, int? Ordinal, ulong IatVa)
{
    public string DisplayName => Name ?? $"#{Ordinal}";
    public string DisplayIatVa => $"0x{IatVa:X}";
}
