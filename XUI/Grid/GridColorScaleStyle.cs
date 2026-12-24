namespace XUI.Grid;

public enum GridColorScaleStyle
{
    /// <summary>
    /// One hue, light → dark: magnitude.
    /// </summary>
    Sequential,
    /// <summary>
    /// Blue → gray → orange around the midpoint: above / below.
    /// </summary>
    Diverging,
    /// <summary>
    /// Your MinColor → (MidColor) → MaxColor.
    /// </summary>
    Custom,
}
