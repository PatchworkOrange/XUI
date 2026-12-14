namespace XUI.Net;

public sealed class XChatMessageEventArgs(XChatMessage message) : EventArgs
{
    public XChatMessage Message { get; } = message;
}
