using System.Text.RegularExpressions;

namespace XUI.AnonNet;

/// <summary>
/// Address routing across networks ("Auto" mode): native schemes first, then
/// Freenet keys and ZeroNet/IPFS scheme rewrites to their local gateways, then
/// host-suffix rules (.onion/.i2p/.loki, bracketed IPv6 = Yggdrasil), then the
/// tab's selected profile, then clearnet/search.
/// </summary>
public static partial class AnonNetRouter
{
    private static readonly string[] FreenetPrefixes = ["CHK@", "SK@", "USK@", "KSK@"];

    public static RouteDecision Decide(
        string input,
        string? selectedNetworkId,
        IReadOnlyDictionary<string, string>? endpointOverrides = null)
    {
        string text = input.Trim();
        string Auto = "auto";
        string selected = string.IsNullOrWhiteSpace(selectedNetworkId) ? Auto : selectedNetworkId!;

        string Endpoint(string id, string fallback) =>
            endpointOverrides != null && endpointOverrides.TryGetValue(id, out string? ep) && ep.Trim().Length > 0
                ? ep.Trim().TrimEnd('/')
                : fallback;

        string Lower = text.ToLowerInvariant();

        // --- native protocols (spoken by the browser itself) ---
        if (Lower.StartsWith("gopher://"))
        {
            return new RouteDecision("gopher", WithDefaultPath(text), true, "gopher");
        }

        if (Lower.StartsWith("gemini://"))
        {
            return new RouteDecision("gemini", WithDefaultPath(text), true, "gemini");
        }

        // --- Freenet keys (bare or freenet://) -> local gateway ---
        string? freenetKey = text;
        if (Lower.StartsWith("freenet://"))
        {
            freenetKey = text["freenet://".Length..];
        }

        if (FreenetPrefixes.Any(p => freenetKey.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            string gateway = Endpoint("freenet", "http://127.0.0.1:8888");
            return new RouteDecision("freenet", $"{gateway}/{freenetKey}", false, null);
        }

        // --- scheme rewrites to gateways ---
        if (Lower.StartsWith("zeronet://"))
        {
            string rest = text["zeronet://".Length..];
            return new RouteDecision("zeronet", $"{Endpoint("zeronet", "http://127.0.0.1:43110")}/{rest}", false, null);
        }

        if (Lower.StartsWith("ipfs://") || Lower.StartsWith("ipns://"))
        {
            string scheme = Lower.StartsWith("ipfs://") ? "ipfs" : "ipns";
            string rest = text[$"{scheme}://".Length..];
            return new RouteDecision("ipfs", $"{Endpoint("ipfs", "http://127.0.0.1:8080")}/{scheme}/{rest}", false, null);
        }

        // --- host-suffix rules ---
        string host = HostOf(text);
        string? suffixNetwork = AnonNetworkCatalog.All.FirstOrDefault(d =>
                d.HostSuffix != null && host.EndsWith(d.HostSuffix, StringComparison.OrdinalIgnoreCase))?.Id;
        if (suffixNetwork != null)
        {
            return new RouteDecision(suffixNetwork, WithScheme(text, "http"), false, null);
        }

        // Bracketed IPv6 literal: only routable over an overlay mesh (Yggdrasil) or directly.
        if (text.Contains('[') && text.Contains(']'))
        {
            return new RouteDecision("yggdrasil", WithScheme(text, "http"), false, null);
        }

        // Bare ZeroNet site address (Base58, starts with 1) when ZeroNet is selected.
        if (string.Equals(selected, "zeronet", StringComparison.OrdinalIgnoreCase)
            && ZeroNetAddressPattern().IsMatch(text.Split('/')[0]))
        {
            return new RouteDecision("zeronet",
                $"{Endpoint("zeronet", "http://127.0.0.1:43110")}/{text}", false, null);
        }

        // --- search / clearnet fallback (profile still honored by the tab) ---
        bool looksLikeHost = !text.Contains(' ') && text.Contains('.');
        string url;
        if (Lower.StartsWith("http://") || Lower.StartsWith("https://"))
        {
            url = text;
        }
        else if (looksLikeHost)
        {
            url = "https://" + text;
        }
        else
        {
            url = "https://www.bing.com/search?q=" + Uri.EscapeDataString(text);
        }

        string profile = selected == Auto ? "clearnet" : selected;
        return new RouteDecision(profile, url, false, null);
    }

    private static string WithDefaultPath(string url)
    {
        try
        {
            var uri = new UriBuilder(url);
            if (uri.Path.Length == 0)
            {
                uri.Path = "/";
            }

            return uri.Uri.AbsoluteUri;
        }
        catch (UriFormatException)
        {
            return url;
        }
    }

    private static string WithScheme(string text, string scheme)
    {
        if (text.Contains("://"))
        {
            return text;
        }

        return $"{scheme}://{text}";
    }

    private static string HostOf(string text)
    {
        string t = text;
        int schemeEnd = t.IndexOf("://", StringComparison.Ordinal);
        if (schemeEnd >= 0)
        {
            t = t[(schemeEnd + 3)..];
        }

        int slash = t.IndexOf('/');
        if (slash >= 0)
        {
            t = t[..slash];
        }

        int at = t.LastIndexOf('@');
        if (at >= 0)
        {
            t = t[(at + 1)..];
        }

        int colon = t.IndexOf(':');
        if (colon >= 0 && !t.StartsWith('['))
        {
            t = t[..colon];
        }

        return t;
    }

    [GeneratedRegex("""^[1-9A-HJ-NP-Za-km-z]{32,35}$""")]
    private static partial Regex ZeroNetAddressPattern();
}
