namespace XUI.HttpProxy;

/// <summary>
/// One captured HTTP transaction (request/response pair).
/// </summary>
public sealed class HttpSessionRecord
{
    public int Id
 { get; init; }

    public DateTimeOffset Timestamp
 { get; init; }

    public string Method { get; init; } = "";
    public string Url { get; init; } = "";
    public string ProtocolVersion { get; init; } = "HTTP/1.1";
    public List<(string Name, string Value)> RequestHeaders { get; init; } = [];
    public byte[] RequestBody { get; init; } = [];

    public int ResponseStatusCode
 { get; init; }

    public string ResponseStatusDescription { get; init; } = "";
    public List<(string Name, string Value)> ResponseHeaders { get; init; } = [];
    public byte[] ResponseBody { get; init; } = [];

    public long DurationMs
 { get; init; }

    public long RequestBytes
 { get; init; }

    public long ResponseBytes
 { get; init; }

    /// <summary>
    /// True for CONNECT tunnels (bodies are TLS-encrypted, not captured).
    /// </summary>
    public bool IsHttpsTunnel
 { get; init; }

    public string? Note
 { get; init; }

    public string Host
    {
        get
        {
            try
            {
                return new Uri(Url).Host;
            }
            catch (UriFormatException)
            {
                return "";
            }
        }
    }

    public string PathAndQuery
    {
        get
        {
            try
            {
                var uri = new Uri(Url);
                return uri.PathAndQuery;
            }
            catch (UriFormatException)
            {
                return Url;
            }
        }
    }
}
