namespace XUI.Net;

public sealed record ImapResult(string Tag, string Status, string Text, IReadOnlyList<string> Untagged)
{
    public bool Ok => Status.Equals("OK", StringComparison.OrdinalIgnoreCase);
}
