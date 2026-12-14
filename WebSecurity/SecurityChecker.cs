using System.Text.RegularExpressions;

namespace XUI.WebSecurity;

/// <summary>
/// Defensive response checks: security headers, cookie flags, and HTML form
/// hygiene. Pure functions over response data (unit-testable without network).
/// </summary>
public static partial class SecurityChecker
{
    public static List<ScanFinding> CheckHeaders(Uri url, IReadOnlyDictionary<string, string> headers)
    {
        var findings = new List<ScanFinding>();
        string Url() => url.ToString();
        bool TryGet(string name, out string value) => headers.TryGetValue(name, out value!);

        if (url.Scheme == Uri.UriSchemeHttps)
        {
            if (!TryGet("Strict-Transport-Security", out string hsts))
            {
                findings.Add(new ScanFinding("Medium", "Headers", "Missing HTTP Strict Transport Security",
                    Url(), "HTTPS responses should send Strict-Transport-Security to prevent protocol downgrade."));
            }
            else
            {
                var m = Regex.Match(hsts, @"max-age\s*=\s*(\d+)", RegexOptions.IgnoreCase);
                if (m.Success && long.TryParse(m.Groups[1].Value, out long maxAge) && maxAge < 31536000)
                {
                    findings.Add(new ScanFinding("Low", "Headers", "Short HSTS max-age",
                        Url(), $"Strict-Transport-Security max-age is {maxAge:N0}s; one year (31536000) is recommended."));
                }
            }
        }

        if (!TryGet("X-Content-Type-Options", out string xcto) || !xcto.Contains("nosniff", StringComparison.OrdinalIgnoreCase))
        {
            findings.Add(new ScanFinding("Low", "Headers", "Missing X-Content-Type-Options: nosniff",
                Url(), "Browsers may MIME-sniff responses, enabling content-type confusion attacks."));
        }

        bool hasCsp = TryGet("Content-Security-Policy", out string csp);
        bool frameProtected = TryGet("X-Frame-Options", out _)
            || (hasCsp && csp.Contains("frame-ancestors", StringComparison.OrdinalIgnoreCase));
        if (!frameProtected)
        {
            findings.Add(new ScanFinding("Low", "Headers", "Missing clickjacking protection",
                Url(), "Send X-Frame-Options or a CSP frame-ancestors directive."));
        }

        if (!hasCsp)
        {
            findings.Add(new ScanFinding("Low", "Headers", "Missing Content-Security-Policy",
                Url(), "No Content-Security-Policy header; XSS impact is not mitigated by CSP."));
        }

        if (!TryGet("Referrer-Policy", out _))
        {
            findings.Add(new ScanFinding("Info", "Headers", "Missing Referrer-Policy",
                Url(), "Full URLs (including query strings) may leak to third-party origins via Referer."));
        }

        if (TryGet("Server", out string server) && server.Any(char.IsDigit))
        {
            findings.Add(new ScanFinding("Info", "Headers", "Server banner disclosure",
                Url(), $"Server header reveals version details: {server}"));
        }

        if (TryGet("X-Powered-By", out string poweredBy))
        {
            findings.Add(new ScanFinding("Info", "Headers", "X-Powered-By disclosure",
                Url(), $"X-Powered-By header exposes technology details: {poweredBy}"));
        }

        return findings;
    }

    public static List<ScanFinding> CheckCookies(Uri url, IEnumerable<string> setCookieHeaders)
    {
        var findings = new List<ScanFinding>();
        string Url() => url.ToString();

        foreach (string header in setCookieHeaders)
        {
            string firstPair = header.Split(';')[0];
            int eq = firstPair.IndexOf('=');
            if (eq <= 0)
            {
                continue;
            }

            string cookieName = firstPair[..eq].Trim();
            string attrs = header.ToLowerInvariant();
            bool isSession = Regex.IsMatch(cookieName,
                "sess|sid|session|auth|token|jwt", RegexOptions.IgnoreCase);

            if (url.Scheme == Uri.UriSchemeHttps && !attrs.Contains("secure"))
            {
                findings.Add(new ScanFinding(isSession ? "Medium" : "Low", "Cookies",
                    $"Cookie '{cookieName}' missing Secure flag", Url(),
                    "Cookie will be sent over plain HTTP connections as well."));
            }

            if (!attrs.Contains("httponly"))
            {
                findings.Add(new ScanFinding(isSession ? "Medium" : "Low", "Cookies",
                    $"Cookie '{cookieName}' missing HttpOnly flag", Url(),
                    "Cookie is readable from JavaScript (document.cookie), aiding XSS session theft."));
            }

            if (!attrs.Contains("samesite="))
            {
                findings.Add(new ScanFinding("Low", "Cookies",
                    $"Cookie '{cookieName}' missing SameSite attribute", Url(),
                    "Without SameSite, the cookie is sent on cross-site requests (CSRF exposure)."));
            }
        }

        return findings;
    }

    [GeneratedRegex(@"<form\b([^>]*)>(.*?)</form>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex FormPattern();

    [GeneratedRegex(@"<input\b([^>]*?)/?>", RegexOptions.IgnoreCase)]
    private static partial Regex InputPattern();

    [GeneratedRegex(@"(src|href)\s*=\s*[""']http://[^""']+[""']", RegexOptions.IgnoreCase)]
    private static partial Regex MixedContentPattern();

    private static string? Attr(string attrs, string name)
    {
        var m = Regex.Match(attrs, $@"\b{name}\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", RegexOptions.IgnoreCase);
        if (!m.Success)
        {
            return null;
        }

        return m.Groups[1].Success ? m.Groups[1].Value
            : m.Groups[2].Success ? m.Groups[2].Value
            : m.Groups[3].Value;
    }

    public static List<ScanFinding> CheckHtml(Uri url, string html)
    {
        var findings = new List<ScanFinding>();
        string Url() => url.ToString();

        foreach (Match formMatch in FormPattern().Matches(html))
        {
            string attrs = formMatch.Groups[1].Value;
            string body = formMatch.Groups[2].Value;
            string method = (Attr(attrs, "method") ?? "GET").ToUpperInvariant();
            string? action = Attr(attrs, "action");

            bool hasPassword = false;
            bool passwordAutocompleteOk = false;
            bool hasCsrfToken = false;
            foreach (Match input in InputPattern().Matches(body))
            {
                string inputAttrs = input.Groups[1].Value;
                string type = (Attr(inputAttrs, "type") ?? "text").ToLowerInvariant();
                string? name = Attr(inputAttrs, "name") ?? "";
                string? autocomplete = Attr(inputAttrs, "autocomplete")?.ToLowerInvariant();

                if (type == "password")
                {
                    hasPassword = true;
                    if (autocomplete is "current-password" or "new-password")
                    {
                        passwordAutocompleteOk = true;
                    }
                }

                if (type == "hidden"
                    && Regex.IsMatch(name, "csrf|xsrf|_token|authenticity_token|RequestVerificationToken", RegexOptions.IgnoreCase))
                {
                    hasCsrfToken = true;
                }
            }

            if (hasPassword && url.Scheme == Uri.UriSchemeHttp)
            {
                findings.Add(new ScanFinding("High", "Forms", "Password form over HTTP",
                    Url(), "Credentials are submitted over unencrypted HTTP on this page."));
            }

            if (hasPassword && !passwordAutocompleteOk)
            {
                findings.Add(new ScanFinding("Low", "Forms", "Password field missing autocomplete hint",
                    Url(), "Password inputs should use autocomplete=\"current-password\" (or \"new-password\") so password managers behave correctly."));
            }

            if (action != null && url.Scheme == Uri.UriSchemeHttps
                && action.StartsWith("http://", StringComparison.OrdinalIgnoreCase))
            {
                findings.Add(new ScanFinding("Medium", "Forms", "Form posts to HTTP from HTTPS page",
                    Url(), $"Form action is plain HTTP: {action}"));
            }

            if (method == "POST" && !hasCsrfToken)
            {
                findings.Add(new ScanFinding("Low", "Forms", "POST form without anti-CSRF token field",
                    Url(), "No hidden csrf/xsrf token field found in this POST form (verify server-side synchronizer tokens)."));
            }
        }

        if (url.Scheme == Uri.UriSchemeHttps)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Match m in MixedContentPattern().Matches(html))
            {
                string snippet = m.Value;
                int q1 = snippet.IndexOfAny(['"', '\'']);
                int q2 = snippet.LastIndexOfAny(['"', '\'']);
                string target = q1 >= 0 && q2 > q1 ? snippet[(q1 + 1)..q2] : snippet;
                if (seen.Add(target))
                {
                    findings.Add(new ScanFinding("Medium", "Mixed content", "Mixed content resource over HTTP",
                        Url(), $"HTTPS page references HTTP resource: {target}"));
                }
            }
        }

        return findings;
    }
}
