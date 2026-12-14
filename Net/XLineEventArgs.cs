namespace XUI.Net;

public sealed class XLineEventArgs(string line) : EventArgs
{
    public string Line { get; } = line;
}
