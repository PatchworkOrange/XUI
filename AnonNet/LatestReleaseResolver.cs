using System.Text.Json;
using System.Text.RegularExpressions;

namespace XUI.AnonNet;

/// <summary>
/// Resolves "the current official Windows download" for a network from its
/// machine-readable source instead of baking in version numbers that rot:
/// Tor Project downloads JSON, the geti2p.net / hyphanet.org download pages,
/// or the latest GitHub release assets.
/// </summary>
public static partial class LatestReleaseResolver
{
    private static readonly HttpClient Http = CreateHttpClient();

    private static HttpClient CreateHttpClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(60) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("OmniNet64/1.0 (+XUI.AnonNet)");
        client.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/json,*/*");
        return client;
    }

    public static async Task<ResolvedArtifact> ResolveAsync(
        AnonNetworkDefinition def,
        CancellationToken ct = default)
    {
        return def.Resolution switch
        {
            SetupResolution.Direct => FromUrl(def.DirectUrl
                ?? throw new InvalidDataException($"{def.Name} has no direct download URL."), def),
            SetupResolution.TorDownloadsJson => await ResolveTorAsync(def, ct).ConfigureAwait(false),
            SetupResolution.I2pDownloadPage => await ResolveI2pAsync(def, ct).ConfigureAwait(false),
            SetupResolution.HyphanetDownloadPage => await ResolveHyphanetAsync(def, ct).ConfigureAwait(false),
            SetupResolution.GitHubLatest => await ResolveGitHubAsync(def, ct).ConfigureAwait(false),
            _ => throw new InvalidOperationException(
                $"{def.Name} has no downloadable Windows artifact ({def.Resolution})."),
        };
    }

    private static ResolvedArtifact FromUrl(string url, AnonNetworkDefinition def, string? sha256 = null)
    {
        string fileName = Uri.UnescapeDataString(new Uri(url).Segments[^1]);
        if (fileName.Length == 0)
        {
            fileName = def.Id + ".download";
        }

        return new ResolvedArtifact(fileName, url, def.ArtifactKind, sha256);
    }

    private static async Task<ResolvedArtifact> ResolveTorAsync(AnonNetworkDefinition def, CancellationToken ct)
    {
        // The Tor Project publishes the current Tor Browser build for each channel.
        string json = await Http.GetStringAsync(
            "https://aus1.torproject.org/torbrowser/update_3/release/download-windows-x86_64.json", ct)
            .ConfigureAwait(false);
        var match = TorBinaryPattern().Match(json);
        if (!match.Success)
        {
            throw new InvalidDataException("Tor downloads JSON did not contain a windows-x86_64 binary URL.");
        }

        return FromUrl(match.Groups[1].Value, def);
    }

    private static async Task<ResolvedArtifact> ResolveI2pAsync(AnonNetworkDefinition def, CancellationToken ct)
    {
        string html = await Http.GetStringAsync("https://geti2p.net/en/download", ct).ConfigureAwait(false);
        var match = I2pWindowsPattern().Match(html);
        if (!match.Success)
        {
            throw new InvalidDataException("geti2p.net download page did not list a Windows installer link.");
        }

        string url = match.Groups[1].Value;

        // The page publishes the SHA-256 near each download link; the first hash
        // shortly after the Windows installer link belongs to that installer.
        string? sha256 = null;
        int windowEnd = Math.Min(html.Length, match.Index + 2000);
        var shaMatch = Sha256Pattern().Match(html.Substring(match.Index, windowEnd - match.Index));
        if (shaMatch.Success)
        {
            sha256 = shaMatch.Value.ToLowerInvariant();
        }

        return FromUrl(url, def, sha256);
    }

    private static async Task<ResolvedArtifact> ResolveHyphanetAsync(AnonNetworkDefinition def, CancellationToken ct)
    {
        string html = await Http.GetStringAsync(
            "https://www.hyphanet.org/pages/download.html", ct).ConfigureAwait(false);
        var match = HyphanetInstallerPattern().Match(html);
        if (!match.Success)
        {
            throw new InvalidDataException("hyphanet.org download page did not list a Windows installer link.");
        }

        return FromUrl(match.Groups[1].Value, def);
    }

    private static async Task<ResolvedArtifact> ResolveGitHubAsync(AnonNetworkDefinition def, CancellationToken ct)
    {
        if (def.GitHubRepo == null || def.GitHubAssetContains == null)
        {
            throw new InvalidDataException($"{def.Name} is not configured for GitHub release resolution.");
        }

        // Fast path: the latest release.
        string latestJson = await Http.GetStringAsync(
            $"https://api.github.com/repos/{def.GitHubRepo}/releases/latest", ct).ConfigureAwait(false);
        using (var latestDoc = JsonDocument.Parse(latestJson))
        {
            if (TryFindAsset(latestDoc.RootElement, def) is { } found)
            {
                return found;
            }
        }

        // Fallback: some projects ship platform builds in an older release than the
        // newest tag (e.g. Lokinet's v0.9.14+ are Linux-only; v0.9.11 has the win64
        // installer). Walk recent releases newest-first.
        string listJson = await Http.GetStringAsync(
            $"https://api.github.com/repos/{def.GitHubRepo}/releases?per_page=10", ct).ConfigureAwait(false);
        using var listDoc = JsonDocument.Parse(listJson);
        foreach (var release in listDoc.RootElement.EnumerateArray())
        {
            if (TryFindAsset(release, def) is { } found)
            {
                return found;
            }
        }

        throw new InvalidDataException(
            $"No recent GitHub release of {def.GitHubRepo} has an asset matching '{def.GitHubAssetContains}'.");
    }

    private static ResolvedArtifact? TryFindAsset(JsonElement release, AnonNetworkDefinition def)
    {
        if (!release.TryGetProperty("assets", out var assets))
        {
            return null;
        }

        foreach (var asset in assets.EnumerateArray())
        {
            string? name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
            string? url = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
            if (name == null || url == null)
            {
                continue;
            }

            if (!name.Contains(def.GitHubAssetContains!, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            string? sha256 = null;
            if (asset.TryGetProperty("digest", out var d) && d.GetString() is { } digest
                && digest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase))
            {
                sha256 = digest["sha256:".Length..].ToLowerInvariant();
            }

            return FromUrl(url, def, sha256);
        }

        return null;
    }

    [GeneratedRegex("\"binary\"\\s*:\\s*\"(https://[^\"]+\\.exe)\"")]
    private static partial Regex TorBinaryPattern();

    [GeneratedRegex("""(https://files\.i2p\.net/[0-9.]+/i2pinstall_[0-9.]+_windows\.exe)""")]
    private static partial Regex I2pWindowsPattern();

    [GeneratedRegex("""(https://[^"'\s<]*FreenetInstaller-\d+\.exe)""")]
    private static partial Regex HyphanetInstallerPattern();

    [GeneratedRegex("""\b[a-f0-9]{64}\b""", RegexOptions.IgnoreCase)]
    private static partial Regex Sha256Pattern();
}
