namespace XUI.Net;

public sealed class XMetaSearch : IDisposable
{
    private readonly HttpClient _http;

    private readonly bool _ownsHttp;

    public List<ISearchProvider> Providers { get; } = new List<ISearchProvider>();

    public XMetaSearch(HttpClient? http = null)
    {
        _http = http ?? new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(15L)
        };
        _ownsHttp = http == null;
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("XUI/1.0 (+meta-search)");
    }

    public static XMetaSearch CreateDefault(string? searxInstance = null)
    {
        XMetaSearch xMetaSearch = new XMetaSearch();
        if (!string.IsNullOrWhiteSpace(searxInstance))
        {
            xMetaSearch.Providers.Add(new SearxProvider(searxInstance));
        }

        xMetaSearch.Providers.Add(new ArchiveOrgProvider());
        xMetaSearch.Providers.Add(new WaybackProvider());
        xMetaSearch.Providers.Add(new WikipediaProvider());
        return xMetaSearch;
    }

    public static XMetaSearch CreateWeb(
        string? searxInstance = null,
        string? braveKey = null,
        string? bingKey = null,
        (string Key, string Cx)? googleCse = null,
        string? yandexUser = null,
        string? yandexKey = null)
    {
        XMetaSearch xMetaSearch = new XMetaSearch();
        if (!string.IsNullOrWhiteSpace(searxInstance))
        {
            xMetaSearch.Providers.Add(new SearxProvider(searxInstance));
        }

        if (!string.IsNullOrWhiteSpace(braveKey))
        {
            xMetaSearch.Providers.Add(new BraveProvider(braveKey));
        }

        if (!string.IsNullOrWhiteSpace(bingKey))
        {
            xMetaSearch.Providers.Add(new BingProvider(bingKey));
        }

        if (googleCse.HasValue)
        {
            (string, string) valueOrDefault = googleCse.GetValueOrDefault();
            if (!string.IsNullOrWhiteSpace(valueOrDefault.Item1))
            {
                xMetaSearch.Providers.Add(new GoogleCseProvider(valueOrDefault.Item1, valueOrDefault.Item2));
            }
        }

        if (!string.IsNullOrWhiteSpace(yandexUser) && !string.IsNullOrWhiteSpace(yandexKey))
        {
            xMetaSearch.Providers.Add(new YandexProvider(yandexUser, yandexKey));
        }

        xMetaSearch.Providers.Add(new ArchiveOrgProvider());
        xMetaSearch.Providers.Add(new WaybackProvider());
        return xMetaSearch;
    }

    public async Task<IReadOnlyList<SearchResult>> SearchAsync(
        string query,
        SearchCategory category = SearchCategory.All,
        CancellationToken ct = default(CancellationToken))
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(query, "query");
        IEnumerable<Task<IReadOnlyList<SearchResult>>> tasks = Providers.Where((ISearchProvider p) => p.Supports(category)).Select(async (ISearchProvider p) =>
        {
            try
            {
                return await p.SearchAsync(query, category, _http, ct).ConfigureAwait(continueOnCapturedContext: false);
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                throw;
            }
            catch
            {
                return Array.Empty<SearchResult>();
            }
        });
        return Merge(await Task.WhenAll(tasks).ConfigureAwait(continueOnCapturedContext: false));
    }

    public static IReadOnlyList<SearchResult> Merge(IReadOnlyList<IReadOnlyList<SearchResult>> perProvider, int k = 60)
    {
        Dictionary<string, (SearchResult, double, HashSet<string>)> dictionary = new Dictionary<string, (SearchResult, double, HashSet<string>)>();
        foreach (IReadOnlyList<SearchResult> item in perProvider)
        {
            for (int i = 0; i < item.Count; i++)
            {
                SearchResult searchResult = item[i];
                string text = NormalizeUrl(searchResult.Url);
                if (text.Length == 0)
                {
                    continue;
                }

                double num = 1.0 / (double)(k + i + 1);
                if (dictionary.TryGetValue(text, out var value))
                {
                    value.Item3.Add(searchResult.Source);
                    var (searchResult2, _, _) = value;
                    if ((string.IsNullOrEmpty(searchResult2.Snippet) && !string.IsNullOrEmpty(searchResult.Snippet))
                        || searchResult.Title.Length > searchResult2.Title.Length)
                    {
                        searchResult2 = searchResult;
                    }

                    dictionary[text] = (searchResult2, value.Item2 + num, value.Item3);
                }
                else
                {
                    dictionary[text] = (searchResult, num, new HashSet<string>(StringComparer.OrdinalIgnoreCase) { searchResult.Source });
                }
            }
        }

        return (from r in dictionary.Values.Select(((SearchResult Best, double Score, HashSet<string> Sources) v) => v.Best with
        {
            Score = v.Score,
            Source = string.Join(", ", v.Sources.OrderBy((string s) => s))
        })
                orderby r.Score descending
                select r).ThenBy((SearchResult r) => r.Title, StringComparer.OrdinalIgnoreCase).ToList();
    }

    public static string NormalizeUrl(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return "";
        }

        if (!Uri.TryCreate(url, UriKind.Absolute, out Uri result))
        {
            return url.Trim().ToLowerInvariant();
        }

        string text = result.Host.ToLowerInvariant();
        if (text.StartsWith("www."))
        {
            text = text.Substring(4);
        }

        string text2 = result.AbsolutePath.TrimEnd('/');
        return (text + text2 + result.Query).ToLowerInvariant();
    }

    public static string SearxCategories(SearchCategory c)
    {
        if (1 == 0)
        {
        }

        string result = c switch
        {
            SearchCategory.Web => "general",
            SearchCategory.Images => "images",
            SearchCategory.Videos => "videos",
            SearchCategory.Files => "files",
            SearchCategory.News => "news",
            SearchCategory.Audio => "music",
            _ => "general,images,videos,news,files,music",
        };
        if (1 == 0)
        {
        }

        return result;
    }

    public static string ArchiveMediaFilter(SearchCategory c)
    {
        if (1 == 0)
        {
        }

        string result = c switch
        {
            SearchCategory.Images => " AND mediatype:image",
            SearchCategory.Videos => " AND mediatype:movies",
            SearchCategory.Audio => " AND mediatype:audio",
            SearchCategory.Files => " AND (mediatype:software OR mediatype:data)",
            SearchCategory.News => " AND mediatype:texts",
            _ => "",
        };
        if (1 == 0)
        {
        }

        return result;
    }

    public void Dispose()
    {
        if (_ownsHttp)
        {
            _http.Dispose();
        }
    }
}
