namespace XUI.Search;

/// <summary>
/// Builds engine URLs from templates: percent-encodes the user query so reserved
/// characters (&amp;, #, +, quotes) can never break out of the query parameter,
/// appends filetype:/site: operators for engines that support them, sanitizes
/// domain queries, and substitutes the region placeholders.
/// </summary>
public static class SearchQueryBuilder
{
    public static string BuildUrl(
        SearchEngine engine,
        string query,
        SearchRegion? region = null,
        string? filetype = null,
        string? site = null)
    {
        region ??= SearchRegions.Global;
        query = (query ?? "").Trim();

        string effectiveQuery = query;
        if (!string.IsNullOrWhiteSpace(filetype) && engine.SupportsFiletype)
        {
            effectiveQuery = AppendToken(effectiveQuery, "filetype:" + CleanToken(filetype));
        }

        if (!string.IsNullOrWhiteSpace(site) && engine.SupportsSite)
        {
            effectiveQuery = AppendToken(effectiveQuery, "site:" + CleanToken(site));
        }

        string host = engine.IsDomainQuery ? SanitizeHost(query) : "";

        string url = engine.UrlTemplate
            .Replace("{qplus}", FormEncode(effectiveQuery))
            .Replace("{q}", Uri.EscapeDataString(effectiveQuery))
            .Replace("{pathq}", Uri.EscapeDataString(query))
            .Replace("{hostq}", Uri.EscapeDataString(host))
            .Replace("{tld}", region.Tld)
            .Replace("{hl}", region.Language)
            .Replace("{gl}", region.CountryCode.ToLowerInvariant())
            .Replace("{cc}", region.CountryCode.ToUpperInvariant())
            .Replace("{setlang}", region.SetLang)
            .Replace("{ddgkp}", region.DdgKl)
            .Replace("{ceid}", Uri.EscapeDataString(region.Ceid));
        return url;
    }

    /// <summary>
    /// Form encoding: %20 becomes + (for engines like Yahoo that expect it).
    /// </summary>
    public static string FormEncode(string value) =>
        Uri.EscapeDataString(value).Replace("%20", "+");

    /// <summary>
    /// Reduces a user-typed URL/host to a bare host name:
    /// "https://WWW.Example.COM:443/a/b?q=1" → "www.example.com".
    /// </summary>
    public static string SanitizeHost(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return "";
        }

        string text = input.Trim().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)[0];

        int scheme = text.IndexOf("://", StringComparison.Ordinal);
        if (scheme >= 0)
        {
            text = text[(scheme + 3)..];
        }

        int path = text.IndexOfAny(['/', '?', '#']);
        if (path >= 0)
        {
            text = text[..path];
        }

        int at = text.LastIndexOf('@');
        if (at >= 0)
        {
            text = text[(at + 1)..];
        }

        if (text.StartsWith('['))
        {
            int close = text.IndexOf(']');
            if (close > 0)
            {
                return text[..(close + 1)].ToLowerInvariant();
            }
        }

        int port = text.IndexOf(':');
        if (port >= 0)
        {
            text = text[..port];
        }

        return text.Trim().TrimEnd('.').ToLowerInvariant();
    }

    private static string AppendToken(string query, string token) =>
        query.Length == 0 ? token : query + " " + token;

    private static string CleanToken(string value)
    {
        // Operators carry no spaces; strip whitespace, leading punctuation,
        // and a duplicated "site:"/"filetype:" prefix the user may have typed.
        var chars = value.Trim().Where(c => !char.IsWhiteSpace(c)).ToArray();
        string token = new string(chars).TrimStart('.', ':');
        if (token.StartsWith("site:", StringComparison.OrdinalIgnoreCase))
        {
            token = token["site:".Length..];
        }
        else if (token.StartsWith("filetype:", StringComparison.OrdinalIgnoreCase))
        {
            token = token["filetype:".Length..];
        }

        return token.TrimStart('.', ':');
    }
}
