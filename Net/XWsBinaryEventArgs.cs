namespace XUI.Net;

public sealed class XWsBinaryEventArgs(byte[] data) : EventArgs
{
    public byte[] Data { get; } = data;
}
