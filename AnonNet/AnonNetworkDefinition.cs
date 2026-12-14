namespace XUI.AnonNet;

/// <summary>
/// Catalog entry describing one anonymous/decentralized network: how the browser
/// reaches it, how to detect an existing install, and how to fetch its current
/// official Windows setup.
/// </summary>
public sealed class AnonNetworkDefinition
{
    public required string Id
 { get; init; }

    public required string Name
 { get; init; }

    public required string Description
 { get; init; }

    public required AnonNetworkKind Kind
 { get; init; }

    /// <summary>
    /// Default loopback endpoint (proxy URL or gateway base), or "" when direct/native.
    /// </summary>
    public required string DefaultEndpoint
 { get; init; }

    /// <summary>
    /// Host suffix that implies this network (".onion", ".i2p", ".loki"), or null.
    /// </summary>
    public string? HostSuffix
 { get; init; }

    /// <summary>
    /// Loopback TCP ports to probe when checking whether the network is live.
    /// </summary>
    public int[] ProbePorts { get; init; } = [];

    /// <summary>
    /// Process base names (no extension) that indicate a running install.
    /// </summary>
    public string[] ProcessNames { get; init; } = [];

    /// <summary>
    /// Folder names to look for under Program Files / AppData / Desktop.
    /// </summary>
    public string[] InstallDirNames { get; init; } = [];

    /// <summary>
    /// Executable/file names that mark an install (also searched on PATH).
    /// </summary>
    public string[] ExeNames { get; init; } = [];

    public SetupResolution Resolution { get; init; } = SetupResolution.Builtin;
    public SetupArtifactKind ArtifactKind { get; init; } = SetupArtifactKind.None;

    /// <summary>
    /// Direct download URL (Resolution = Direct).
    /// </summary>
    public string? DirectUrl
 { get; init; }

    /// <summary>
    /// Official download/project page (Resolution = PageOnly, or shown as a link).
    /// </summary>
    public string? PageUrl
 { get; init; }

    /// <summary>
    /// GitHub owner/repo (Resolution = GitHubLatest).
    /// </summary>
    public string? GitHubRepo
 { get; init; }

    /// <summary>
    /// Substring the desired release asset name must contain (Resolution = GitHubLatest).
    /// </summary>
    public string? GitHubAssetContains
 { get; init; }

    /// <summary>
    /// Honest setup/usage notes shown in the UI.
    /// </summary>
    public string Notes { get; init; } = "";
}
