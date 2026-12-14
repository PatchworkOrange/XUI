namespace XUI.Downloads;

/// <summary>
/// Progress snapshot for one download. TotalBytes/EtaSeconds are -1 when unknown.
/// </summary>
public sealed record DownloadProgress(long BytesDownloaded, long TotalBytes, double SpeedBps, double EtaSeconds);
