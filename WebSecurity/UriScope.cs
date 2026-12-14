namespace XUI.WebSecurity;

/// <summary>
/// URL normalisation and same-host scope checks for crawling.
/// </summary>
public static class UriScope
{
    /// <summary>
    /// Strips the fragment and the scheme's default port.
    /// </summary>
    public static Uri Normalize(Uri uri)
    {
        var builder = new UriBuilder(uri) { Fragment = "" };
        if ((builder.Scheme == Uri.UriSchemeHttp && builder.Port == 80)
            || (builder.Scheme == Uri.UriSchemeHttps && builder.Port == 443))
        {
            builder.Port = -1;
        }

        return builder.Uri;
    }

    public static bool IsHttp(Uri uri) =>
        uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps;

    /// <summary>
    /// True when the candidate belongs to the crawl scope rooted at <paramref name="root"/>.
    /// </summary>
    public static bool IsInScope(Uri candidate, Uri root, bool includeSubdomains)
    {
        if (!IsHttp(candidate))
        {
            return false;
        }

        if (string.Equals(candidate.Host, root.Host, StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return includeSubdomains
            && candidate.Host.EndsWith("." + root.Host, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Heuristic: does this URL path look like an HTML page worth fetching?
    /// </summary>
    public static bool LooksLikeHtmlPage(Uri uri)
    {
        string path = uri.AbsolutePath;
        if (path.EndsWith('/'))
        {
            return true;
        }

        string ext = Path.GetExtension(path);
        if (ext.Length == 0)
        {
            return true;
        }

        return ext.ToLowerInvariant() is ".html" or ".htm" or ".php" or ".aspx" or ".asp"
            or ".jsp" or ".cfm" or ".shtml" or ".xhtml";
    }
}
