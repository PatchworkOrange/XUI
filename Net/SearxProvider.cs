using System.Text.Json;

namespace XUI.Net;

public sealed class SearxProvider : ISearchProvider
{
    private readonly string _baseUrl;

    private readonly string? _engines;

    public string Name => "SearXNG";

    public SearxProvider(string baseUrl, string? engines = null)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _engines = engines;
    }

    public bool Supports(SearchCategory category)
    {
        return true;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        string url = $"{_baseUrl}/search?q={Uri.EscapeDataString(query)}&format=json&categories={XMetaSearch.SearxCategories(category)}";
        string engines = _engines;
        if (engines != null && engines.Length > 0)
        {
            url = url + "&engines=" + Uri.EscapeDataString(_engines);
        }

        using JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false));
        List<SearchResult> results = new List<SearchResult>();
        if (doc.RootElement.TryGetProperty("results", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement r in arr.EnumerateArray())
            {
                string link = (r.TryGetProperty("url", out var u) ? (u.GetString() ?? "") : "");
                if (link.Length != 0)
                {
                    string title = (r.TryGetProperty("title", out var t) ? (t.GetString() ?? link) : link);
                    string snip = (r.TryGetProperty("content", out var c) ? c.GetString() : null);
                    string thumb;
                    JsonElement im;
                    if (r.TryGetProperty("thumbnail", out var th))
                    {
                        thumb = th.GetString();
                    }
                    else
                    {
                        thumb = (r.TryGetProperty("img_src", out im) ? im.GetString() : null);
                    }

                    string eng = (r.TryGetProperty("engine", out var e) ? e.GetString() : null);
                    results.Add(new SearchResult(title, link, snip, (eng != null && eng.Length > 0) ? (Name + ":" + eng) : Name)
                    {
                        Category = category,
                        Thumbnail = thumb
                    });
                    u = default;
                    t = default;
                    c = default;
                    th = default;
                    im = default;
                    e = default;
                }
            }
        }

        return results;
    }
}
