namespace XUI.Net;

public static class XFinger
{
    public static Task<string> QueryAsync(
        string host,
        string user = "",
        int port = 79,
        int timeoutMs = 8000,
        CancellationToken ct = default(CancellationToken))
    {
        return XLineProtocol.ReadAllAsync(host, port, user + "\r\n", timeoutMs, ct);
    }
}
