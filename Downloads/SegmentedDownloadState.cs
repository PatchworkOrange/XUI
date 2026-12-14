namespace XUI.Downloads;

/// <summary>
/// Resume metadata saved next to the .part file.
/// </summary>
public sealed class SegmentedDownloadState
{
    public string Url { get; set; } = "";

    public long TotalLength
 { get; set; }

    public List<SegmentState> Segments { get; set; } = [];
}
