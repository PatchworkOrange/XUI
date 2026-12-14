namespace XUI.Net;

public interface ISearchProvider
{
    string Name
 { get; }

    bool Supports(SearchCategory category);

    Task<IReadOnlyList<SearchResult>> SearchAsync(string query, SearchCategory category, HttpClient http, CancellationToken ct);
}
