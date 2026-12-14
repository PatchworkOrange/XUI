using System.Text.Json;

namespace XUI.Net;

public sealed class DuckDuckGoProvider : ISearchProvider
{
    public string Name => "DuckDuckGo";

    public bool Supports(SearchCategory category)
    {
        return category == SearchCategory.All || category == SearchCategory.Web;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        string url = "https://api.duckduckgo.com/?q=" + Uri.EscapeDataString(query) + "&format=json&no_redirect=1&no_html=1&t=XUI";
        using JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false));
        JsonElement root = doc.RootElement;
        List<SearchResult> results = new List<SearchResult>();
        string absUrl = default;
        int num;
        if (root.TryGetProperty("AbstractURL", out var au))
        {
            absUrl = au.GetString();
            num = ((absUrl != null && absUrl.Length > 0) ? 1 : 0);
        }
        else
        {
            num = 0;
        }

        if (num != 0)
        {
            string heading = (root.TryGetProperty("Heading", out var h) ? (h.GetString() ?? absUrl) : absUrl);
            string abs = (root.TryGetProperty("AbstractText", out var at) ? at.GetString() : null);
            results.Add(new SearchResult(heading, absUrl, abs, Name));
        }

        if (root.TryGetProperty("RelatedTopics", out var rel) && rel.ValueKind == JsonValueKind.Array)
        {
            string link = default;
            foreach (JsonElement r in rel.EnumerateArray())
            {
                int num2;
                if (r.TryGetProperty("FirstURL", out var fu))
                {
                    link = fu.GetString();
                    num2 = ((link != null && link.Length > 0) ? 1 : 0);
                }
                else
                {
                    num2 = 0;
                }

                if (num2 != 0)
                {
                    string text = (r.TryGetProperty("Text", out var t) ? (t.GetString() ?? link) : link);
                    results.Add(new SearchResult((text.Length > 80) ? (text.Substring(0, 80) + "…") : text, link, text, Name));
                    t = default;
                }

                fu = default;
                link = null;
            }
        }

        return results;
    }
}
