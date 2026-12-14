namespace XUI.Net;

public sealed class XClientEventArgs(XServerClient client) : EventArgs
{
    public XServerClient Client { get; } = client;
}
