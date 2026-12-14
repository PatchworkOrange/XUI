namespace XUI.Net;

public sealed class XSocketErrorEventArgs(Exception error) : EventArgs
{
    public Exception Error { get; } = error;
}
