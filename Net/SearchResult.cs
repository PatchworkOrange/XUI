namespace XUI.Net;

public sealed record SearchResult(string Title, string Url, string? Snippet, string Source)
{
    public double Score
 { get; set; }

    public SearchCategory Category { get; set; } = SearchCategory.Web;

    public string? Thumbnail
 { get; set; }

    public override string ToString()
    {
        return $"{Title} — {Url} [{Source}]";
    }
}
