namespace XUI.PE;

/// <summary>
/// One entry-point packer signature: display name, target bitness
/// (0 = any, 32 = x86, 64 = x64), a byte pattern (null = full wildcard) and
/// optional per-byte masks (0xFF exact, 0xF0/0x0F nibble wildcards from PEiD).
/// </summary>
public sealed record PeSignature(
    string Name,
    int Bitness,
    byte?[] Pattern,
    byte[]? PatternMasks = null);
