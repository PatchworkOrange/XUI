using System.Net;
using System.Text;

namespace XUI.AnonNet;

/// <summary>
/// Renders a <see cref="GopherDocument"/> as a small HTML page for embedding in a web view.
/// </summary>
public static class GopherRenderer
{
    public static string ToHtml(GopherDocument doc)
    {
        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\">");
        sb.Append($"<title>{WebUtility.HtmlEncode(doc.Host)} — Gopher</title>");
        sb.Append("<style>body{background:#14141c;color:#e8e8f0;font-family:Segoe UI,Arial,sans-serif;margin:2em}" +
                  "h1{font-size:16px;color:#9bb4e8}a{color:#8ecbff;text-decoration:none}a:hover{text-decoration:underline}" +
                  ".t{color:#888} pre{white-space:pre-wrap;font-family:Consolas,monospace}</style></head><body>");
        sb.Append($"<h1>gopher://{WebUtility.HtmlEncode(doc.Host)}:{doc.Port}</h1>");

        if (doc.IsBinary)
        {
            sb.Append($"<p>This is a binary Gopher resource ({doc.RawBytes.Length:N0} bytes). " +
                      "Use the browser's download prompt / address bar to fetch it as text instead.</p>");
        }
        else if (doc.Entries.Count > 0 && doc.Entries.Any(e => e.Type != 'i'))
        {
            sb.Append("<pre>");
            foreach (var entry in doc.Entries)
            {
                sb.Append(RenderEntry(entry)).Append('\n');
            }

            sb.Append("</pre>");
        }
        else
        {
            sb.Append($"<pre>{WebUtility.HtmlEncode(doc.Text)}</pre>");
        }

        sb.Append("</body></html>");
        return sb.ToString();
    }

    private static string RenderEntry(GopherEntry entry)
    {
        string display = WebUtility.HtmlEncode(entry.Display);
        return entry.Type switch
        {
            '1' or '0' or '7' => $"<a href=\"{WebUtility.HtmlEncode(EntryUrl(entry))}\">{display}</a>",
            'h' => $"<a href=\"{WebUtility.HtmlEncode(HtmlTarget(entry))}\">{display}</a>",
            '2' => $"<span class=\"t\">[CSO] {display}</span>",
            '3' => $"<span class=\"t\">[error] {display}</span>",
            'i' => display,
            _ => $"<span class=\"t\">[{entry.Type}] {display}</span>",
        };
    }

    private static string EntryUrl(GopherEntry entry) =>
        $"gopher://{entry.Host}:{entry.Port}/{entry.Selector.TrimStart('/')}";

    private static string HtmlTarget(GopherEntry entry)
    {
        // Type 'h' menus put the real URL in the selector, sometimes prefixed with "URL:".
        string selector = entry.Selector;
        if (selector.StartsWith("URL:", StringComparison.OrdinalIgnoreCase))
        {
            selector = selector[4..];
        }

        return selector;
    }
}
