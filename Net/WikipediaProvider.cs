using System.Text.Json;

namespace XUI.Net;

public sealed class WikipediaProvider(string lang = "en") : ISearchProvider
{
    public string Name => "Wikipedia";

    public bool Supports(SearchCategory category)
    {
        return category == SearchCategory.All || category == SearchCategory.Web || category == SearchCategory.News;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        string url = "https://" + lang + ".wikipedia.org/w/api.php?action=opensearch&limit=10&namespace=0&format=json&search=" + Uri.EscapeDataString(query);
        using JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false));
        JsonElement root = doc.RootElement;
        List<SearchResult> results = new List<SearchResult>();
        if (root.ValueKind != JsonValueKind.Array || root.GetArrayLength() < 4)
        {
            return results;
        }

        JsonElement titles = root[1];
        JsonElement descs = root[2];
        JsonElement urls = root[3];
        for (int i = 0; i < titles.GetArrayLength(); i++)
        {
            string title = titles[i].GetString() ?? "";
            string link = ((i < urls.GetArrayLength()) ? (urls[i].GetString() ?? "") : "");
            string desc = ((i < descs.GetArrayLength()) ? descs[i].GetString() : null);
            if (link.Length > 0)
            {
                results.Add(new SearchResult(title, link, desc, Name)
                {
                    Category = SearchCategory.Web
                });
            }
        }

        return results;
    }
}
