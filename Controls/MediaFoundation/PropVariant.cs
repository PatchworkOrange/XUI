using System.Runtime.InteropServices;

namespace XUI.Controls.MediaFoundation;

/// <summary>
/// PROPVARIANT (the 8-byte union form IMFSourceReader.SetCurrentPosition needs; VT_I8 = 20).
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 8)]
public struct PropVariant
{
    public ushort Vt;
    public ushort Reserved1;
    public ushort Reserved2;
    public ushort Reserved3;
    public long Data;

    public static PropVariant FromLong(long value) => new()
    {
        Vt = 20,
        Data = value
    };
}
