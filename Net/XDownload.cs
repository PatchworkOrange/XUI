namespace XUI.Net;

public sealed class XDownload
{
    internal CancellationTokenSource? Cts;

    public Uri Url
 { get; }

    public string FilePath
 { get; internal set; }

    public string FileName => Path.GetFileName(FilePath);

    public long TotalBytes
 { get; internal set; }

    public long DownloadedBytes
 { get; internal set; }

    public double SpeedBytesPerSec
 { get; internal set; }

    public DownloadState State { get; internal set; } = DownloadState.Queued;

    public string? Error
 { get; internal set; }

    public bool SupportsResume
 { get; internal set; }

    public double Fraction => (TotalBytes <= 0) ? 0.0 : Math.Clamp((double)DownloadedBytes / (double)TotalBytes, 0.0, 1.0);

    public event EventHandler? Changed;

    public XDownload(Uri url, string filePath)
    {
        Url = url;
        FilePath = filePath;
    }

    internal void RaiseChanged()
    {
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public override string ToString()
    {
        return $"{FileName} — {XTorrent.HumanSize(DownloadedBytes)}/{XTorrent.HumanSize(TotalBytes)} ({Fraction:P0}) [{State}]";
    }
}
