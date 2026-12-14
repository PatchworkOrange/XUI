namespace XUI.Net;

public sealed record RfbPixelFormat(
    byte BitsPerPixel,
    byte Depth,
    bool BigEndian,
    bool TrueColor,
    int RedMax,
    int GreenMax,
    int BlueMax,
    byte RedShift,
    byte GreenShift,
    byte BlueShift)
{
    public static RfbPixelFormat Bgra32 => new RfbPixelFormat(32, 24, BigEndian: false, TrueColor: true, 255, 255, 255, 16, 8, 0);

    public byte[] ToBytes()
    {
        return new byte[16]
        {
            BitsPerPixel,
            Depth,
            (byte)(BigEndian ? 1u : 0u),
            (byte)(TrueColor ? 1u : 0u),
            (byte)(RedMax >> 8),
            (byte)(RedMax & 0xFF),
            (byte)(GreenMax >> 8),
            (byte)(GreenMax & 0xFF),
            (byte)(BlueMax >> 8),
            (byte)(BlueMax & 0xFF),
            RedShift,
            GreenShift,
            BlueShift,
            0,
            0,
            0
        };
    }

    public static RfbPixelFormat Parse(ReadOnlySpan<byte> b)
    {
        return new RfbPixelFormat(
            b[0],
            b[1],
            b[2] != 0,
            b[3] != 0,
            (b[4] << 8) | b[5],
            (b[6] << 8) | b[7],
            (b[8] << 8) | b[9],
            b[10],
            b[11],
            b[12]);
    }
}
