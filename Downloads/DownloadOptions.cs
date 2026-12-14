namespace XUI.Downloads;

/// <summary>
/// Segmented download tuning.
/// </summary>
public sealed class DownloadOptions
{
    /// <summary>
    /// Parallel range segments (ignored when the server lacks range support).
    /// </summary>
    public int Segments { get; init; } = 4;

    /// <summary>
    /// Per-download speed cap in bytes/second (0 = unlimited).
    /// </summary>
    public long MaxBytesPerSecond
 { get; init; }

    public string UserAgent { get; init; } = "DownloadManager64/1.0";

    public int BufferSize { get; init; } = 81920;
}
