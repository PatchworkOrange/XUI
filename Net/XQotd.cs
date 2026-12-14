namespace XUI.Net;

public static class XQotd
{
    public static Task<string> GetAsync(string host, int port = 17, int timeoutMs = 6000, CancellationToken ct = default(CancellationToken))
    {
        return XLineProtocol.ReadAllAsync(host, port, null, timeoutMs, ct);
    }
}
