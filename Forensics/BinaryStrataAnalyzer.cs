using XUI.PE;

namespace XUI.Forensics;

/// <summary>
/// Divides a binary into blocks annotated with Shannon entropy, printable-byte
/// ratio, and the first known magic signature found inside the block.
/// </summary>
public static class BinaryStrataAnalyzer
{
    private static readonly (string Name, byte[] Magic)[] Signatures =
    [
        ("ZIP", [0x50, 0x4B, 0x03, 0x04]),
        ("PNG", [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]),
        ("JPEG", [0xFF, 0xD8, 0xFF]),
        ("GIF", [0x47, 0x49, 0x46, 0x38]),
        ("PDF", [0x25, 0x50, 0x44, 0x46]),
        ("ELF", [0x7F, 0x45, 0x4C, 0x46]),
        ("RAR", [0x52, 0x61, 0x72, 0x21]),
        ("7z", [0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C]),
        ("GZIP", [0x1F, 0x8B, 0x08]),
        ("MZ/PE", [0x4D, 0x5A]),
        ("SQLite", [0x53, 0x51, 0x4C, 0x69, 0x74, 0x65]),
    ];

    public static List<StrataBlock> Analyze(byte[] data, int blockSize = 4096)
    {
        if (blockSize <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(blockSize));
        }

        var blocks = new List<StrataBlock>();
        if (data.Length == 0)
        {
            return blocks;
        }

        // First signature occurrence per block wins.
        var signatureByBlock = new Dictionary<int, string>();
        foreach (var (name, magic) in Signatures)
        {
            int at = 0;
            ReadOnlySpan<byte> span = data;
            while (at <= data.Length - magic.Length)
            {
                int found = span[at..].IndexOf(magic);
                if (found < 0)
                {
                    break;
                }

                int absolute = at + found;
                int blockIndex = absolute / blockSize;
                if (!signatureByBlock.ContainsKey(blockIndex))
                {
                    signatureByBlock[blockIndex] = name;
                }

                at = absolute + 1;
                if (signatureByBlock.Count >= 4096)
                {
                    break;
                }
            }
        }

        int index = 0;
        for (int offset = 0; offset < data.Length; offset += blockSize, index++)
        {
            int length = Math.Min(blockSize, data.Length - offset);
            var slice = data.AsSpan(offset, length);
            double entropy = PeEntropy.Compute(slice);
            int printable = 0;
            foreach (byte b in slice)
            {
                if (b is >= 32 and <= 126 or (byte)'\t' or (byte)'\r' or (byte)'\n')
                {
                    printable++;
                }
            }

            signatureByBlock.TryGetValue(index, out string? signature);
            blocks.Add(new StrataBlock(offset, length, entropy,
                length == 0 ? 0 : (double)printable / length, signature));
        }

        return blocks;
    }
}
