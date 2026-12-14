namespace XUI.Native;

internal struct TRACKMOUSEEVENT
{
    public int cbSize;

    public uint dwFlags;

    public nint hwndTrack;

    public uint dwHoverTime;
}
