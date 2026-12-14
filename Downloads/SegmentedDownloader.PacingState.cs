using System.Diagnostics;

namespace XUI.Downloads;

public static partial class SegmentedDownloader
{
    private sealed class PacingState
    {
        public readonly Stopwatch Watch = Stopwatch.StartNew();
        public long BytesAtStart;
    }
}
