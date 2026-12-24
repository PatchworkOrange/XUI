using System.Data;

namespace XUI.Charts;

public enum HeatmapColorScale
{
    /// <summary>
    /// Magnitude: one hue, light → dark (more = stronger).
    /// </summary>
    Sequential,
    /// <summary>
    /// Polarity around <see cref="XHeatmap.DivergingCenter"/>: blue below, orange above, gray at the center.
    /// </summary>
    Diverging,
}
