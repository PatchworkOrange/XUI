using System.Text.Json;

namespace XUI.Net;

public sealed class GoogleCseProvider(string apiKey, string cx) : ISearchProvider
{
    public string Name => "Google";

    public bool Supports(SearchCategory category)
    {
        return category == SearchCategory.All || category == SearchCategory.Web || category == SearchCategory.Images;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        string url = $"https://www.googleapis.com/customsearch/v1?key={Uri.EscapeDataString(apiKey)}&cx={Uri.EscapeDataString(cx)}&q={Uri.EscapeDataString(query)}";
        if (category == SearchCategory.Images)
        {
            url += "&searchType=image";
        }

        using JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false));
        List<SearchResult> results = new List<SearchResult>();
        if (doc.RootElement.TryGetProperty("items", out var arr) && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement r in arr.EnumerateArray())
            {
                string link = (r.TryGetProperty("link", out var u) ? (u.GetString() ?? "") : "");
                if (link.Length != 0)
                {
                    string title = (r.TryGetProperty("title", out var t) ? (t.GetString() ?? link) : link);
                    string snip = (r.TryGetProperty("snippet", out var s) ? s.GetString() : null);
                    results.Add(new SearchResult(title, link, snip, Name)
                    {
                        Category = ((category != SearchCategory.Images) ? SearchCategory.Web : SearchCategory.Images)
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
