namespace XUI.Search;

/// <summary>
/// One searchable engine. <see cref="UrlTemplate"/> may contain placeholders:
/// {q} URL-encoded query, {qplus} form-encoded query (+ for spaces),
/// {hostq} sanitized domain/host, {pathq} path-segment-encoded query,
/// {tld} region Google TLD, {hl} region language, {gl} region country (lower),
/// {cc} region country (upper), {setlang} region setlang, {ddgkp} DuckDuckGo
/// region code, {ceid} Google News edition (CC:lang).
/// </summary>
public sealed record SearchEngine(
    string Id,
    string Name,
    string CategoryId,
    string UrlTemplate,
    bool DefaultEnabled = false,
    bool SupportsFiletype = false,
    bool SupportsSite = false,
    bool IsDomainQuery = false,
    string? Note = null)
{
    /// <summary>
    /// Scheme + host derived from the template (engine home page).
    /// </summary>
    public string HomeUrl
    {
        get
        {
            int schemeEnd = UrlTemplate.IndexOf("://", StringComparison.Ordinal);
            if (schemeEnd < 0)
            {
                return UrlTemplate;
            }

            int pathStart = UrlTemplate.IndexOf('/', schemeEnd + 3);
            return pathStart < 0 ? UrlTemplate : UrlTemplate[..pathStart] + "/";
        }
    }
}
