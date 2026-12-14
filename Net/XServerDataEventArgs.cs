using System.Text;

namespace XUI.Net;

public sealed class XServerDataEventArgs(XServerClient client, byte[] data) : EventArgs
{
    public XServerClient Client { get; } = client;

    public byte[] Data { get; } = data;

    public string Text => Encoding.UTF8.GetString(Data);
}
