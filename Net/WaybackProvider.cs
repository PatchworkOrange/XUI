using System.Text.Json;

namespace XUI.Net;

public sealed class WaybackProvider : ISearchProvider
{
    public string Name => "Wayback";

    public bool Supports(SearchCategory category)
    {
        return category == SearchCategory.All || category == SearchCategory.Web;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        string q = query.Trim();
        if (q.Contains(' ') || !q.Contains('.'))
        {
            return Array.Empty<SearchResult>();
        }

        string target = (q.Contains("://") ? q : (q + "/*"));
        string url = "http://web.archive.org/cdx/search/cdx?url=" + Uri.EscapeDataString(target) + "&output=json&limit=15&collapse=urlkey&filter=statuscode:200";
        using JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false));
        List<SearchResult> results = new List<SearchResult>();
        JsonElement root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Array)
        {
            return results;
        }

        for (int i = 1; i < root.GetArrayLength(); i++)
        {
            JsonElement row = root[i];
            if (row.GetArrayLength() >= 3)
            {
                string ts = row[1].GetString() ?? "";
                string orig = row[2].GetString() ?? "";
                if (orig.Length != 0)
                {
                    string snapshot = "https://web.archive.org/web/" + ts + "/" + orig;
                    string when = ((ts.Length >= 8) ? $"{ts.Substring(0, 4)}-{ts.Substring(4, 2)}-{ts.Substring(6, 2)}" : ts);
                    results.Add(new SearchResult(orig + " — archived " + when, snapshot, "Wayback Machine snapshot", Name)
                    {
                        Category = SearchCategory.Web
                    });
                }
            }
        }

        return results;
    }
}
