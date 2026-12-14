using System.Text.Json;

namespace XUI.Net;

public sealed class BraveProvider(string apiKey) : ISearchProvider
{
    public string Name => "Brave";

    public bool Supports(SearchCategory category)
    {
        return category == SearchCategory.All || category == SearchCategory.Web || category == SearchCategory.News;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        using HttpRequestMessage req = new HttpRequestMessage(
            HttpMethod.Get,
            "https://api.search.brave.com/res/v1/web/search?q=" + Uri.EscapeDataString(query) + "&count=10");
        req.Headers.TryAddWithoutValidation("X-Subscription-Token", apiKey);
        req.Headers.TryAddWithoutValidation("Accept", "application/json");
        using HttpResponseMessage resp = await http.SendAsync(req, ct).ConfigureAwait(continueOnCapturedContext: false);
        resp.EnsureSuccessStatusCode();
        using JsonDocument doc = JsonDocument.Parse(await resp.Content
            .ReadAsStringAsync(ct)
            .ConfigureAwait(continueOnCapturedContext: false));
        List<SearchResult> results = new List<SearchResult>();
        if (doc.RootElement.TryGetProperty("web", out var web)
            && web.TryGetProperty("results", out var arr)
            && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement r in arr.EnumerateArray())
            {
                string link = (r.TryGetProperty("url", out var u) ? (u.GetString() ?? "") : "");
                if (link.Length != 0)
                {
                    string title = (r.TryGetProperty("title", out var t) ? (t.GetString() ?? link) : link);
                    string snip = (r.TryGetProperty("description", out var d) ? d.GetString() : null);
                    results.Add(new SearchResult(title, link, snip, Name)
                    {
                        Category = SearchCategory.Web
                    });
                    u = default;
                    t = default;
                    d = default;
                }
            }
        }

        return results;
    }
}
