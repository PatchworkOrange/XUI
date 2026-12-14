namespace XUI.Net;

public sealed class XWsTextEventArgs(string text) : EventArgs
{
    public string Text { get; } = text;
}
