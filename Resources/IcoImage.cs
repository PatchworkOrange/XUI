namespace XUI.Resources;

/// <summary>
/// One image inside an .ico file (PNG-compressed or DIB data).
/// </summary>
public sealed record IcoImage(int Width, int Height, int ColorCount, short Planes, short BitCount, byte[] Data);
