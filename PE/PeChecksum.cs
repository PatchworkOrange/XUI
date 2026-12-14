namespace XUI.PE;

/// <summary>
/// PE checksum (the optional-header CheckSum field): 16-bit word sum with carry
/// folding, skipping the checksum field itself, plus the file length.
/// </summary>
public static class PeChecksum
{
    /// <summary>
    /// File offset of the CheckSum field for a PE with the given e_lfanew.
    /// </summary>
    public static int ChecksumFieldOffset(int elfanew) => elfanew + 4 + 20 + 64;

    public static bool TryGetChecksumOffset(byte[] data, out int offset)
    {
        offset = -1;
        if (data.Length < 0x40)
        {
            return false;
        }

        int elfanew = BitConverter.ToInt32(data, 0x3C);
        if (elfanew < 0 || elfanew + 24 + 64 + 4 > data.Length)
        {
            return false;
        }

        string sig = System.Text.Encoding.ASCII.GetString(data, elfanew, 4);
        if (sig != "PE\0\0")
        {
            return false;
        }

        offset = ChecksumFieldOffset(elfanew);
        return offset + 4 <= data.Length;
    }

    public static uint Compute(byte[] data, int checksumOffset = -1)
    {
        ulong sum = 0;
        for (int i = 0; i + 1 < data.Length; i += 2)
        {
            uint word = (uint)(data[i] | (data[i + 1] << 8));
            if (i == checksumOffset || i == checksumOffset + 2)
            {
                word = 0;
            }

            sum += word;
            sum = (sum & 0xFFFF) + (sum >> 16);
        }

        if (data.Length % 2 == 1)
        {
            int i = data.Length - 1;
            if (i != checksumOffset && i != checksumOffset + 2)
            {
                sum += data[i];
            }

            sum = (sum & 0xFFFF) + (sum >> 16);
        }

        while (sum > 0xFFFF)
        {
            sum = (sum & 0xFFFF) + (sum >> 16);
        }

        return (uint)sum + (uint)data.Length;
    }

    /// <summary>
    /// Computes and writes the checksum. Returns the value (0 when not a PE).
    /// </summary>
    public static uint Fix(byte[] data)
    {
        if (!TryGetChecksumOffset(data, out int offset))
        {
            return 0;
        }

        WriteU32(data, offset, 0);
        uint value = Compute(data, offset);
        WriteU32(data, offset, value);
        return value;
    }

    public static bool Verify(byte[] data, uint stored)
    {
        if (!TryGetChecksumOffset(data, out int offset))
        {
            return false;
        }

        return Compute(data, offset) == stored;
    }

    internal static void WriteU32(byte[] data, int offset, uint value) =>
        BitConverter.GetBytes(value).CopyTo(data, offset);

    internal static void WriteU16(byte[] data, int offset, ushort value) =>
        BitConverter.GetBytes(value).CopyTo(data, offset);

    internal static void WriteU64(byte[] data, int offset, ulong value) =>
        BitConverter.GetBytes(value).CopyTo(data, offset);
}
