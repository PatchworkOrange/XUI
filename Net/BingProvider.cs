using System.Text.Json;

namespace XUI.Net;

public sealed class BingProvider(string apiKey) : ISearchProvider
{
    public string Name => "Bing";

    public bool Supports(SearchCategory category)
    {
        return category == SearchCategory.All || category == SearchCategory.Web || category == SearchCategory.News;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        using HttpRequestMessage req = new HttpRequestMessage(
            HttpMethod.Get,
            "https://api.bing.microsoft.com/v7.0/search?q=" + Uri.EscapeDataString(query) + "&count=10");
        req.Headers.TryAddWithoutValidation("Ocp-Apim-Subscription-Key", apiKey);
        using HttpResponseMessage resp = await http.SendAsync(req, ct).ConfigureAwait(continueOnCapturedContext: false);
        resp.EnsureSuccessStatusCode();
        using JsonDocument doc = JsonDocument.Parse(await resp.Content
            .ReadAsStringAsync(ct)
            .ConfigureAwait(continueOnCapturedContext: false));
        List<SearchResult> results = new List<SearchResult>();
        if (doc.RootElement.TryGetProperty("webPages", out var wp)
            && wp.TryGetProperty("value", out var arr)
            && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement r in arr.EnumerateArray())
            {
                string link = (r.TryGetProperty("url", out var u) ? (u.GetString() ?? "") : "");
                if (link.Length != 0)
                {
                    string title = (r.TryGetProperty("name", out var t) ? (t.GetString() ?? link) : link);
                    string snip = (r.TryGetProperty("snippet", out var s) ? s.GetString() : null);
                    results.Add(new SearchResult(title, link, snip, Name)
                    {
                        Category = SearchCategory.Web
                    });
                    u = default;
                    t = default;
                    s = default;
                }
            }
        }

        return results;
    }
}
