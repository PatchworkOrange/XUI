using System.Diagnostics;
using System.Text.RegularExpressions;

namespace XUI.Proxying;

/// <summary>
/// Health-checks a proxy by fetching a test URL through it, measuring latency
/// and extracting the exit IP from the response body when present.
/// </summary>
public static partial class ProxyChecker
{
    private static readonly Regex JsonIpPattern = IpJson();
    private static readonly Regex PlainIpPattern = IpPlain();

    public static async Task<ProxyCheckResult> CheckAsync(
        ProxyEndpoint proxy,
        string testUrl = "https://api.ipify.org?format=json",
        int timeoutSeconds = 8,
        CancellationToken ct = default)
    {
        var handler = new HttpClientHandler
        {
            Proxy = proxy.ToWebProxy(),
            UseProxy = true,
            AllowAutoRedirect = false,
        };
        using var client = new HttpClient(handler)
        {
            Timeout = TimeSpan.FromSeconds(Math.Max(1, timeoutSeconds)),
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("ProxyRotator64/1.0");

        var sw = Stopwatch.StartNew();
        try
        {
            using var response = await client.GetAsync(testUrl, ct);
            string body = await response.Content.ReadAsStringAsync(ct);
            sw.Stop();
            if (!response.IsSuccessStatusCode)
            {
                return new ProxyCheckResult(proxy, false, (int)sw.ElapsedMilliseconds, null,
                    $"HTTP {(int)response.StatusCode}");
            }

            return new ProxyCheckResult(proxy, true, (int)sw.ElapsedMilliseconds, ExtractExitIp(body), null);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or InvalidOperationException or IOException)
        {
            sw.Stop();
            string message = ex.InnerException?.Message ?? ex.Message;
            return new ProxyCheckResult(proxy, false, (int)sw.ElapsedMilliseconds, null, message);
        }
    }

    private static string? ExtractExitIp(string body)
    {
        var json = JsonIpPattern.Match(body);
        if (json.Success)
        {
            return json.Groups[1].Value;
        }

        var plain = PlainIpPattern.Match(body.Trim());
        return plain.Success ? plain.Value : null;
    }

    [GeneratedRegex(@"""ip""\s*:\s*""([^""]+)""", RegexOptions.IgnoreCase)]
    private static partial Regex IpJson();

    [GeneratedRegex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b")]
    private static partial Regex IpPlain();
}
