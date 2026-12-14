using System.Net;
using System.Text;

namespace XUI.AnonNet;

/// <summary>
/// Renders text/gemini (and error/input responses) as a small HTML page.
/// </summary>
public static class GeminiRenderer
{
    public static string ToHtml(GeminiResponse response)
    {
        var sb = new StringBuilder();
        string title = TitleFrom(response.BodyText) ?? response.Url;
        sb.Append("<!DOCTYPE html><html><head><meta charset=\"utf-8\">");
        sb.Append($"<title>{WebUtility.HtmlEncode(title)}</title>");
        sb.Append("<style>body{background:#14141c;color:#e8e8f0;font-family:Segoe UI,Arial,sans-serif;" +
                  "margin:2em auto;max-width:760px;line-height:1.55;padding:0 1em}" +
                  "h1{font-size:1.5em}h2{font-size:1.25em}h3{font-size:1.1em}" +
                  "a{color:#8ecbff;text-decoration:none}a:hover{text-decoration:underline}" +
                  "pre{background:#1e1e28;padding:1em;overflow:auto}blockquote{border-left:3px solid #555;margin-left:0;padding-left:1em;color:#bbb}" +
                  ".err{color:#ff8f8f}</style></head><body>");

        if (!response.IsSuccess)
        {
            string label = response.Status switch
            {
                10 or 11 => "Input requested",
                40 => "Temporary failure",
                41 => "Server unavailable",
                42 => "CGI error",
                43 => "Proxy error",
                50 => "Page not found",
                51 => "Host not found",
                52 => "SSL error",
                53 => "SSL protocol error",
                59 => "Bad request",
                60 => "Client certificate required",
                61 => "Certificate not authorized",
                62 => "Certificate not valid",
                _ => "Request failed",
            };
            sb.Append($"<h1 class=\"err\">{response.Status} — {label}</h1>");
            sb.Append($"<p>{WebUtility.HtmlEncode(response.Meta)}</p>");
            sb.Append("<p>Gemini responses with status 10/11 ask for input: add a query to the address " +
                      "(<code>gemini://host/path?your+input</code>) and press Enter.</p>");
        }
        else if (response.BodyText.Length == 0)
        {
            sb.Append($"<p>Non-text Gemini payload ({response.BodyBytes.Length:N0} bytes, {WebUtility.HtmlEncode(response.Meta)}).</p>");
        }
        else
        {
            sb.Append(RenderGemtext(response));
        }

        sb.Append("</body></html>");
        return sb.ToString();
    }

    private static string RenderGemtext(GeminiResponse response)
    {
        var sb = new StringBuilder();
        var baseUri = new Uri(response.Url);
        bool inPre = false;
        bool inList = false;

        void CloseList()
        {
            if (inList)
            {
                sb.Append("</ul>");
                inList = false;
            }
        }

        foreach (string rawLine in response.BodyText.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'))
        {
            string line = rawLine;
            if (line.StartsWith("```", StringComparison.Ordinal))
            {
                if (inPre)
                {
                    sb.Append("</pre>");
                    inPre = false;
                }
                else
                {
                    CloseList();
                    sb.Append("<pre>");
                    inPre = true;
                }

                continue;
            }

            if (inPre)
            {
                sb.Append(WebUtility.HtmlEncode(line)).Append('\n');
                continue;
            }

            if (line.StartsWith("=>", StringComparison.Ordinal))
            {
                CloseList();
                string rest = line[2..].Trim();
                var parts = rest.Split([' ', '\t'], 2);
                string href = parts[0];
                string label = parts.Length > 1 && parts[1].Trim().Length > 0 ? parts[1].Trim() : href;
                string absolute = new Uri(baseUri, href).AbsoluteUri;
                sb.Append($"<p><a href=\"{WebUtility.HtmlEncode(absolute)}\">{WebUtility.HtmlEncode(label)}</a></p>");
            }
            else if (line.StartsWith("# ", StringComparison.Ordinal))
            {
                CloseList();
                sb.Append($"<h1>{WebUtility.HtmlEncode(line[2..])}</h1>");
            }
            else if (line.StartsWith("## ", StringComparison.Ordinal))
            {
                CloseList();
                sb.Append($"<h2>{WebUtility.HtmlEncode(line[3..])}</h2>");
            }
            else if (line.StartsWith("### ", StringComparison.Ordinal))
            {
                CloseList();
                sb.Append($"<h3>{WebUtility.HtmlEncode(line[4..])}</h3>");
            }
            else if (line.StartsWith("* ", StringComparison.Ordinal))
            {
                if (!inList)
                {
                    sb.Append("<ul>");
                    inList = true;
                }

                sb.Append($"<li>{WebUtility.HtmlEncode(line[2..])}</li>");
            }
            else if (line.StartsWith("> ", StringComparison.Ordinal))
            {
                CloseList();
                sb.Append($"<blockquote>{WebUtility.HtmlEncode(line[2..])}</blockquote>");
            }
            else if (line.Trim().Length == 0)
            {
                CloseList();
                sb.Append("<p>&nbsp;</p>");
            }
            else
            {
                CloseList();
                sb.Append($"<p>{WebUtility.HtmlEncode(line)}</p>");
            }
        }

        if (inPre)
        {
            sb.Append("</pre>");
        }

        CloseList();
        return sb.ToString();
    }

    private static string? TitleFrom(string bodyText)
    {
        foreach (string line in bodyText.Replace("\r\n", "\n").Split('\n'))
        {
            if (line.StartsWith("# ", StringComparison.Ordinal))
            {
                return line[2..].Trim();
            }
        }

        return null;
    }
}
