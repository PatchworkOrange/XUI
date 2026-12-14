namespace XUI.AnonNet;

/// <summary>
/// Outcome of a verified download.
/// </summary>
public sealed record DownloadResult(
    string Path,
    long Bytes,
    string Sha256Hex);
