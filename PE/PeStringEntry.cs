namespace XUI.PE;

/// <summary>
/// One printable string found in a binary (ASCII or UTF-16LE).
/// </summary>
public sealed record PeStringEntry(long Offset, string Kind, string Text)
{
    public string DisplayOffset => $"0x{Offset:X}";
}
