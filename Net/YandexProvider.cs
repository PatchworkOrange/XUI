using System.Xml.Linq;

namespace XUI.Net;

public sealed class YandexProvider(string user, string apiKey) : ISearchProvider
{
    public string Name => "Yandex";

    public bool Supports(SearchCategory category)
    {
        return category == SearchCategory.All || category == SearchCategory.Web;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct)
    {
        string url = $"https://yandex.com/search/xml?user={Uri.EscapeDataString(user)}&key={Uri.EscapeDataString(apiKey)}&query={Uri.EscapeDataString(query)}";
        string xml = await http.GetStringAsync(url, ct).ConfigureAwait(continueOnCapturedContext: false);
        List<SearchResult> results = new List<SearchResult>();
        XDocument docx = XDocument.Parse(xml);
        foreach (XElement doc in docx.Descendants("doc"))
        {
            string link = doc.Element("url")?.Value ?? "";
            if (link.Length != 0)
            {
                string title = doc.Element("title")?.Value ?? link;
                string snip = doc.Element("passages")?.Value ?? doc.Element("headline")?.Value;
                results.Add(new SearchResult(title, link, snip, Name)
                {
                    Category = SearchCategory.Web
                });
            }
        }

        return results;
    }
}
