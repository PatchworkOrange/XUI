namespace XUI.Downloads;

/// <summary>
/// Outcome of a download attempt (Success=false with Error="Canceled" means paused).
/// </summary>
public sealed record DownloadResult(bool Success, long BytesWritten, string? Error);
