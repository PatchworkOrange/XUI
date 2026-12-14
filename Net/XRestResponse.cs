using System.Text.Json;

namespace XUI.Net;

public sealed class XRestResponse
{
    public int Status
 { get; set; }

    public bool IsSuccess
 { get; set; }

    public string Body
 { get; set; }

    public IReadOnlyDictionary<string, string> Headers
 { get; set; }

    public string? ReasonPhrase
 { get; set; }

    public T? Json<T>(JsonSerializerOptions? options = null)
    {
        return string.IsNullOrWhiteSpace(Body) ? default(T) : JsonSerializer.Deserialize<T>(Body, options ?? XRestClient.JsonOptions);
    }

    public override string ToString()
    {
        return $"{Status} {ReasonPhrase} ({Body.Length} bytes)";
    }
}
