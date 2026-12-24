namespace XUI.Controls;

/// <summary>
/// Rendering mode for <see cref="XEntropyGraph"/>.
/// </summary>
public enum EntropyGraphMode
{
    /// <summary>
    /// Filled curve over offset.
    /// </summary>
    Curve,

    /// <summary>
    /// Per-sample vertical bars (histogram).
    /// </summary>
    Histogram,
}
