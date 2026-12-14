namespace XUI.Net;

public sealed record XHttpResult(bool Success, int StatusCode, string? ReasonPhrase, long ElapsedMs, string? Server, string? Error)
{
    public override string ToString()
    {
        return Success ? $"{StatusCode} {ReasonPhrase} ({ElapsedMs}ms)" : ("error: " + Error);
    }
}
