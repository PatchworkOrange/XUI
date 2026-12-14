using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.RegularExpressions;

namespace XUI.WebSecurity;

/// <summary>
/// Safe, rate-limited same-host site crawler with defensive checks (headers,
/// cookies, forms, TLS certificate, well-known sensitive paths with soft-404
/// suppression). Read-only GET requests only — no fuzzing or exploit payloads.
/// Intended for sites you own or are authorized to assess.
/// </summary>
public static partial class SiteScanner
{
    private static readonly string[] SensitivePaths =
    [
        "/.env", "/.git/config", "/.git/HEAD", "/.svn/entries",
        "/backup.zip", "/backup.sql", "/database.sql", "/config.json",
    ];

    private static readonly HashSet<string> BinaryExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".png", ".jpg", ".jpeg", ".gif", ".webp", ".ico", ".css", ".js", ".pdf", ".zip",
        ".gz", ".mp4", ".mp3", ".woff", ".woff2", ".ttf", ".eot", ".wasm", ".exe", ".dll",
    };

    [GeneratedRegex(@"<\s*(?:a|link|area)\b[^>]*?\bhref\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", RegexOptions.IgnoreCase)]
    private static partial Regex LinkPattern();

    [GeneratedRegex(@"<\s*(?:script|img|iframe|embed|source)\b[^>]*?\bsrc\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", RegexOptions.IgnoreCase)]
    private static partial Regex SrcPattern();

    [GeneratedRegex(@"<\s*form\b[^>]*?\baction\s*=\s*(?:""([^""]*)""|'([^']*)'|([^\s>]+))", RegexOptions.IgnoreCase)]
    private static partial Regex FormActionPattern();

    [GeneratedRegex(@"<\s*title[^>]*>(.*?)</\s*title\s*>", RegexOptions.IgnoreCase | RegexOptions.Singleline)]
    private static partial Regex TitlePattern();

    public static async Task<ScanResult> ScanAsync(
        string target,
        ScanOptions? options = null,
        Action<string>? log = null,
        Action<CrawlPage>? onPage = null,
        Action<ScanFinding>? onFinding = null,
        CancellationToken ct = default)
    {
        options ??= new ScanOptions();
        var started = DateTimeOffset.UtcNow;
        Uri root = NormalizeTarget(target);
        var result = new ScanResult { Target = root.ToString() };

        void AddFinding(ScanFinding finding)
        {
            result.Findings.Add(finding);
            onFinding?.Invoke(finding);
        }

        var certCapture = new CertCapture();
        var handler = new HttpClientHandler
        {
            AllowAutoRedirect = true,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
            ServerCertificateCustomValidationCallback = (_, cert, _, errors) =>
            {
                lock (certCapture)
                {
                    if (!certCapture.Captured)
                    {
                        certCapture.Certificate = cert;
                        certCapture.Errors = errors;
                        certCapture.Captured = true;
                    }
                }

                return true; // continue scanning; certificate problems become findings
            },
        };
        using var client = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds)) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);

        var noRedirectHandler = new HttpClientHandler
        {
            AllowAutoRedirect = false,
            AutomaticDecompression = DecompressionMethods.GZip | DecompressionMethods.Deflate,
        };
        using var probeClient = new HttpClient(noRedirectHandler) { Timeout = TimeSpan.FromSeconds(Math.Max(1, options.TimeoutSeconds)) };
        probeClient.DefaultRequestHeaders.UserAgent.ParseAdd(options.UserAgent);

        try
        {
            RobotsRules? robots = null;
            if (options.RespectRobots)
            {
                try
                {
                    string robotsText = await GetStringLimitedAsync(client, new Uri(root, "/robots.txt"), options, ct);
                    robots = RobotsRules.Parse(robotsText);
                    log?.Invoke("Fetched robots.txt");
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
                {
                    log?.Invoke($"robots.txt unavailable ({ex.GetType().Name}) — continuing");
                }
            }

            (int BaselineStatus, long BaselineLength) baseline = (404, -1);
            if (options.CheckSensitivePaths)
            {
                baseline = await FetchBaselineAsync(probeClient, root, options, ct);
            }

            var visited = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var queue = new Queue<(Uri Url, int Depth)>();
            Uri start = UriScope.Normalize(root);
            queue.Enqueue((start, 0));
            visited.Add(start.ToString());

            var reportedHostChecks = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var reportedCookies = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var reportedForms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            int fetched = 0;
            bool firstRequest = true;

            while (queue.Count > 0)
            {
                ct.ThrowIfCancellationRequested();
                if (fetched >= options.MaxPages)
                {
                    log?.Invoke($"Page budget reached ({options.MaxPages}) — stopping crawl");
                    break;
                }

                var (url, depth) = queue.Dequeue();
                if (robots != null && !robots.IsAllowed(url.AbsolutePath))
                {
                    continue;
                }

                if (!firstRequest && options.DelayMs > 0)
                {
                    await Task.Delay(options.DelayMs, ct);
                }

                firstRequest = false;

                fetched++;
                CrawlPage page;
                string? html = null;
                try
                {
                    using var response = await client.GetAsync(url, ct);
                    string contentType = response.Content.Headers.ContentType?.ToString() ?? "";
                    string body = await ReadLimitedAsync(response.Content, options.MaxResponseBytes, ct);
                    bool isHtml = contentType.Contains("html", StringComparison.OrdinalIgnoreCase)
                        || body.TrimStart().StartsWith('<');
                    string? title = isHtml ? ExtractTitle(body) : null;
                    page = new CrawlPage(url.ToString(), depth, (int)response.StatusCode, contentType, body.Length, title);
                    result.Pages.Add(page);
                    onPage?.Invoke(page);
                    log?.Invoke($"[{fetched}] GET {url} -> {(int)response.StatusCode} (depth {depth})");

                    Uri finalUri = UriScope.Normalize(response.RequestMessage?.RequestUri ?? url);
                    string hostKey = $"{finalUri.Scheme}://{finalUri.Host}";
                    if (isHtml && reportedHostChecks.Add(hostKey))
                    {
                        var headers = CollectHeaders(response);
                        foreach (var finding in SecurityChecker.CheckHeaders(finalUri, headers))
                        {
                            AddFinding(finding);
                        }
                    }

                    if (response.Headers.TryGetValues("Set-Cookie", out var cookies))
                    {
                        foreach (var finding in SecurityChecker.CheckCookies(finalUri, cookies))
                        {
                            string key = finding.Title;
                            if (reportedCookies.Add(key))
                            {
                                AddFinding(finding);
                            }
                        }
                    }

                    if (isHtml && response.IsSuccessStatusCode)
                    {
                        html = body;
                        foreach (var finding in SecurityChecker.CheckHtml(finalUri, body))
                        {
                            string key = finding.Title + "|" + finding.Url;
                            if (reportedForms.Add(key))
                            {
                                AddFinding(finding);
                            }
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    throw;
                }
                catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException
                                           or InvalidOperationException or IOException)
                {
                    log?.Invoke($"Failed {url}: {ex.Message}");
                    continue;
                }

                if (html == null || depth >= options.MaxDepth)
                {
                    continue;
                }

                foreach (Uri link in ExtractLinks(url, html))
                {
                    if (!UriScope.IsInScope(link, root, options.IncludeSubdomains))
                    {
                        continue;
                    }

                    if (!UriScope.LooksLikeHtmlPage(link))
                    {
                        continue;
                    }

                    if (robots != null && !robots.IsAllowed(link.AbsolutePath))
                    {
                        continue;
                    }

                    string key = link.ToString();
                    if (visited.Add(key))
                    {
                        queue.Enqueue((link, depth + 1));
                    }
                }
            }

            if (options.CheckSensitivePaths)
            {
                await ProbeSensitivePathsAsync(probeClient, root, baseline, options, AddFinding, log, ct);
            }

            ReportCertificate(certCapture, root, AddFinding);

            result.Completed = true;
            return result;
        }
        catch (OperationCanceledException)
        {
            result.Completed = false;
            result.Duration = DateTimeOffset.UtcNow - started;
            throw;
        }
        finally
        {
            result.Duration = DateTimeOffset.UtcNow - started;
        }
    }

    // ---------------------------------------------------------------- helpers

    private static Uri NormalizeTarget(string target)
    {
        string text = target.Trim();
        if (Uri.TryCreate(text, UriKind.Absolute, out var uri) && UriScope.IsHttp(uri))
        {
            return UriScope.Normalize(uri);
        }

        if (Uri.TryCreate("https://" + text, UriKind.Absolute, out var https))
        {
            return UriScope.Normalize(https);
        }

        throw new ArgumentException($"Invalid target URL: {target}", nameof(target));
    }

    private static async Task<string> GetStringLimitedAsync(
        HttpClient client, Uri url, ScanOptions options, CancellationToken ct)
    {
        using var response = await client.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        return await ReadLimitedAsync(response.Content, options.MaxResponseBytes, ct);
    }

    private static async Task<string> ReadLimitedAsync(HttpContent content, int maxBytes, CancellationToken ct)
    {
        await using var stream = await content.ReadAsStreamAsync(ct);
        using var ms = new MemoryStream();
        var buffer = new byte[8192];
        int total = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer, ct)) > 0)
        {
            total += read;
            if (total > maxBytes)
            {
                ms.Write(buffer, 0, Math.Max(0, read - (total - maxBytes)));
                break;
            }

            ms.Write(buffer, 0, read);
        }

        return Encoding.UTF8.GetString(ms.ToArray());
    }

    private static Dictionary<string, string> CollectHeaders(HttpResponseMessage response)
    {
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var h in response.Headers)
        {
            headers[h.Key] = string.Join(", ", h.Value);
        }

        foreach (var h in response.Content.Headers)
        {
            if (!headers.ContainsKey(h.Key))
            {
                headers[h.Key] = string.Join(", ", h.Value);
            }
        }

        return headers;
    }

    private static string? ExtractTitle(string html)
    {
        var m = TitlePattern().Match(html);
        if (!m.Success)
        {
            return null;
        }

        string title = Regex.Replace(m.Groups[1].Value, @"\s+", " ").Trim();
        return title.Length > 0 ? title : null;
    }

    private static IEnumerable<Uri> ExtractLinks(Uri baseUri, string html)
    {
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var pattern in new[] { LinkPattern(), SrcPattern(), FormActionPattern() })
        {
            foreach (Match m in pattern.Matches(html))
            {
                string? href = m.Groups[1].Success ? m.Groups[1].Value
                    : m.Groups[2].Success ? m.Groups[2].Value
                    : m.Groups[3].Value;
                if (string.IsNullOrWhiteSpace(href))
                {
                    continue;
                }

                href = href.Trim();
                if (href.StartsWith('#') || href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase)
                    || href.StartsWith("tel:", StringComparison.OrdinalIgnoreCase)
                    || href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase)
                    || href.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                if (!Uri.TryCreate(baseUri, href, out var resolved))
                {
                    continue;
                }

                if (!UriScope.IsHttp(resolved))
                {
                    continue;
                }

                if (BinaryExtensions.Contains(Path.GetExtension(resolved.AbsolutePath)))
                {
                    continue;
                }

                Uri normalized = UriScope.Normalize(resolved);
                if (seen.Add(normalized.ToString()))
                {
                    yield return normalized;
                }
            }
        }
    }

    private static async Task<(int Status, long Length)> FetchBaselineAsync(
        HttpClient client, Uri root, ScanOptions options, CancellationToken ct)
    {
        try
        {
            var url = new Uri(root, "/__radskipfish_notfound_" + Guid.NewGuid().ToString("N")[..8]);
            using var response = await client.GetAsync(url, ct);
            string body = await ReadLimitedAsync(response.Content, options.MaxResponseBytes, ct);
            return ((int)response.StatusCode, body.Length);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
        {
            return (404, -1);
        }
    }

    private static async Task ProbeSensitivePathsAsync(
        HttpClient client,
        Uri root,
        (int Status, long Length) baseline,
        ScanOptions options,
        Action<ScanFinding> addFinding,
        Action<string>? log,
        CancellationToken ct)
    {
        bool baselineIsCatchAll = baseline.Status is >= 200 and < 300;
        foreach (string path in SensitivePaths)
        {
            ct.ThrowIfCancellationRequested();
            if (options.DelayMs > 0)
            {
                await Task.Delay(options.DelayMs, ct);
            }

            var url = new Uri(root, path);
            int status;
            long length;
            try
            {
                using var response = await client.GetAsync(url, ct);
                status = (int)response.StatusCode;
                string body = await ReadLimitedAsync(response.Content, options.MaxResponseBytes, ct);
                length = body.Length;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException)
            {
                log?.Invoke($"Sensitive probe {path} failed: {ex.Message}");
                continue;
            }

            if (status is >= 200 and < 300)
            {
                if (baselineIsCatchAll
                    && status == baseline.Status
                    && baseline.Length >= 0
                    && Math.Abs(length - baseline.Length) <= Math.Max(16, baseline.Length / 50))
                {
                    log?.Invoke($"Sensitive probe {path} suppressed (soft-404 catch-all)");
                    continue;
                }

                string severity = path is "/.env" or "/.git/config" ? "High" : "Medium";
                addFinding(new ScanFinding(severity, "Sensitive paths",
                    $"Sensitive path exposed: {path}", url.ToString(),
                    $"Server returned HTTP {status} with {length:N0} bytes for a well-known sensitive file. Verify it does not disclose secrets and block it at the server."));
            }
            else if (status == 403)
            {
                addFinding(new ScanFinding("Info", "Sensitive paths",
                    $"Sensitive path exists (forbidden): {path}", url.ToString(),
                    "Server returned HTTP 403 — the path exists but is protected. Confirm protection is complete."));
            }
        }
    }

    private static void ReportCertificate(CertCapture capture, Uri root, Action<ScanFinding> addFinding)
    {
        if (root.Scheme != Uri.UriSchemeHttps)
        {
            return;
        }

        X509Certificate2? cert;
        SslPolicyErrors errors;
        lock (capture)
        {
            cert = capture.Certificate;
            errors = capture.Errors;
        }

        if (cert == null)
        {
            return;
        }

        var now = DateTimeOffset.Now;
        var notAfter = new DateTimeOffset(cert.NotAfter);
        if (notAfter < now)
        {
            addFinding(new ScanFinding("High", "TLS", "TLS certificate expired", root.ToString(),
                $"Certificate for {cert.GetNameInfo(X509NameType.SimpleName, false)} expired on {notAfter:yyyy-MM-dd}."));
        }
        else if (notAfter - now < TimeSpan.FromDays(30))
        {
            addFinding(new ScanFinding("Medium", "TLS", "TLS certificate expiring soon", root.ToString(),
                $"Certificate for {cert.GetNameInfo(X509NameType.SimpleName, false)} expires on {notAfter:yyyy-MM-dd} (within 30 days)."));
        }

        if (errors != SslPolicyErrors.None)
        {
            addFinding(new ScanFinding("Medium", "TLS", "TLS certificate validation errors", root.ToString(),
                $"Chain validation reported: {errors}."));
        }
    }
}
