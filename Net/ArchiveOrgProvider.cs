using System.Text.Json;

namespace XUI.Net;

public sealed class ArchiveOrgProvider : ISearchProvider
{
    public string Name => "Archive.org";

    public bool Supports(SearchCategory category)
    {
        return category != SearchCategory.News;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        string q = "(" + query + ")" + XMetaSearch.ArchiveMediaFilter(category);
        string url = "https://archive.org/advancedsearch.php?q=" + Uri.EscapeDataString(q) + "&fl[]=identifier&fl[]=title&fl[]=mediatype&fl[]=description&rows=15&page=1&output=json";
        using JsonDocument doc = JsonDocument.Parse(await http.GetStringAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false));
        List<SearchResult> results = new List<SearchResult>();
        if (doc.RootElement.TryGetProperty("response", out var resp)
            && resp.TryGetProperty("docs", out var arr)
            && arr.ValueKind == JsonValueKind.Array)
        {
            foreach (JsonElement r in arr.EnumerateArray())
            {
                string id = (r.TryGetProperty("identifier", out var i) ? (i.GetString() ?? "") : "");
                if (id.Length != 0)
                {
                    string title = (r.TryGetProperty("title", out var t) ? Flatten(t) : id);
                    string mt = (r.TryGetProperty("mediatype", out var m) ? (m.GetString() ?? "") : "");
                    string desc = (r.TryGetProperty("description", out var d) ? Flatten(d) : null);
                    results.Add(new SearchResult(
                        title,
                        "https://archive.org/details/" + id,
                        string.IsNullOrEmpty(mt) ? desc : ("[" + mt + "] " + desc),
                        Name)
                    {
                        Category = MapMedia(mt),
                        Thumbnail = "https://archive.org/services/img/" + id
                    });
                    i = default;
                    t = default;
                    m = default;
                    d = default;
                }
            }
        }

        return results;
    }

    private static string Flatten(JsonElement e)
    {
        return (e.ValueKind == JsonValueKind.Array) ? string.Join(" ", from x in e.EnumerateArray()
                                                                       select x.GetString()) : (e.GetString() ?? "");
    }

    private static SearchCategory MapMedia(string mt)
    {
        if (1 == 0)
        {
        }

        SearchCategory result;
        switch (mt)
        {
            case "image":
                result = SearchCategory.Images;
                break;
            case "movies":
                result = SearchCategory.Videos;
                break;
            case "audio":
                result = SearchCategory.Audio;
                break;
            case "software":
            case "data":
                result = SearchCategory.Files;
                break;
            default:
                result = SearchCategory.Web;
                break;
        }

        if (1 == 0)
        {
        }

        return result;
    }
}
