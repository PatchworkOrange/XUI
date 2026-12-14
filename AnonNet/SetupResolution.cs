namespace XUI.AnonNet;

/// <summary>
/// How the current official download for a network is located.
/// </summary>
public enum SetupResolution
{
    /// <summary>
    /// Nothing to download — built into the browser.
    /// </summary>
    Builtin,
    /// <summary>
    /// Fixed direct download URL.
    /// </summary>
    Direct,
    /// <summary>
    /// Resolve via the Tor Project's machine-readable downloads JSON.
    /// </summary>
    TorDownloadsJson,
    /// <summary>
    /// Scrape the official I2P download page for the current Windows installer + SHA-256.
    /// </summary>
    I2pDownloadPage,
    /// <summary>
    /// Scrape the official Hyphanet download page for the current Windows installer.
    /// </summary>
    HyphanetDownloadPage,
    /// <summary>
    /// Resolve the latest GitHub release asset of a repository.
    /// </summary>
    GitHubLatest,
    /// <summary>
    /// No official Windows binary — open the project's download page instead.
    /// </summary>
    PageOnly,
}
