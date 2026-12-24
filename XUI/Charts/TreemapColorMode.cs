using System.Data;

namespace XUI.Charts;

public enum TreemapColorMode
{
    /// <summary>
    /// Each top-level group keeps one palette color (in fixed order); its children share it.
    /// </summary>
    Group,
    /// <summary>
    /// One hue, light (small) to dark (large) by value.
    /// </summary>
    Value,
}
