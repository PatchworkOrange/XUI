namespace XUI.Resources;

public static partial class PeResourceExtractor
{
    private readonly record struct Section(uint VirtualAddress, uint VirtualSize, uint RawSize, uint RawOffset);
}
