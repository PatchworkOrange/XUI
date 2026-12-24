namespace XUI.Charts;

/// <summary>
/// A colored band of a gauge scale.
/// </summary>
public readonly record struct GaugeRange(double From, double To, Color Color);
