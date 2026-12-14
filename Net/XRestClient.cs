using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace XUI.Net;

public sealed class XRestClient : IDisposable
{
    public static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions(JsonSerializerDefaults.Web)
    {
        WriteIndented = false
    };

    private readonly HttpClient _http;

    private readonly bool _ownsHttp;

    public HttpRequestHeaders DefaultHeaders => _http.DefaultRequestHeaders;

    public TimeSpan Timeout
    {
        get
        {
            return _http.Timeout;
        }
        set
        {
            _http.Timeout = value;
        }
    }

    public XRestClient(string? baseUrl = null, HttpClient? http = null)
    {
        _http = http ?? new HttpClient();
        _ownsHttp = http == null;
        if (!string.IsNullOrWhiteSpace(baseUrl))
        {
            _http.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
        }

        _http.DefaultRequestHeaders.UserAgent.ParseAdd("XUI/1.0");
    }

    public void SetBearerToken(string? token)
    {
        _http.DefaultRequestHeaders.Authorization = (string.IsNullOrEmpty(token) ? null : new AuthenticationHeaderValue("Bearer", token));
    }

    public Task<XRestResponse> GetAsync(string url, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(HttpMethod.Get, url, null, ct);
    }

    public Task<XRestResponse> PostAsync(string url, object? body, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(HttpMethod.Post, url, body, ct);
    }

    public Task<XRestResponse> PutAsync(string url, object? body, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(HttpMethod.Put, url, body, ct);
    }

    public Task<XRestResponse> PatchAsync(string url, object? body, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(HttpMethod.Patch, url, body, ct);
    }

    public Task<XRestResponse> DeleteAsync(string url, CancellationToken ct = default(CancellationToken))
    {
        return SendAsync(HttpMethod.Delete, url, null, ct);
    }

    public async Task<T?> GetJsonAsync<T>(string url, CancellationToken ct = default(CancellationToken))
    {
        return (await GetAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false)).Json<T>();
    }

    public async Task<T?> PostJsonAsync<T>(string url, object body, CancellationToken ct = default(CancellationToken))
    {
        return (await PostAsync(url, body, ct).ConfigureAwait(continueOnCapturedContext: false)).Json<T>();
    }

    public async Task<XRestResponse> SendAsync(
        HttpMethod method,
        string url,
        object? body,
        CancellationToken ct = default(CancellationToken))
    {
        using HttpRequestMessage req = new HttpRequestMessage(method, url);
        if (body != null)
        {
            string json = (body as string) ?? JsonSerializer.Serialize(body, JsonOptions);
            req.Content = new StringContent(json, Encoding.UTF8, (body is string) ? "text/plain" : "application/json");
        }

        using HttpResponseMessage resp = await _http.SendAsync(req, ct).ConfigureAwait(continueOnCapturedContext: false);
        string content = await resp.Content.ReadAsStringAsync(ct).ConfigureAwait(continueOnCapturedContext: false);
        Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (KeyValuePair<string, IEnumerable<string>> h in resp.Headers)
        {
            headers[h.Key] = string.Join(", ", h.Value);
        }

        foreach (KeyValuePair<string, IEnumerable<string>> h2 in resp.Content.Headers)
        {
            headers[h2.Key] = string.Join(", ", h2.Value);
        }

        return new XRestResponse
        {
            Status = (int)resp.StatusCode,
            IsSuccess = resp.IsSuccessStatusCode,
            Body = content,
            ReasonPhrase = resp.ReasonPhrase,
            Headers = headers
        };
    }

    public static string BuildQuery(IEnumerable<KeyValuePair<string, string>> parameters)
    {
        List<string> list = (from p in parameters
                             where !string.IsNullOrEmpty(p.Key)
                             select Uri.EscapeDataString(p.Key) + "=" + Uri.EscapeDataString(p.Value ?? "")).ToList();
        return (list.Count == 0) ? "" : ("?" + string.Join("&", list));
    }

    public void Dispose()
    {
        if (_ownsHttp)
        {
            _http.Dispose();
        }
    }
}
