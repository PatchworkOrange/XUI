namespace XUI.Grid;

/// <summary>
/// What the rules decided for one cell.
/// </summary>
internal struct GridCellStyle
{
    public Color Back;
    public Color Fore;
    public FontStyle Font;
    public double Bar;         // NaN = none; -1..1 (negatives draw left of the axis)
    public double BarAxis;     // 0..1: where zero sits in the cell
    public Color BarColor;
    public int Icon;           // -1 = none; 0 = best
    public GridIconSet IconSet;
    public double IconLevel;   // 0..1 (stars, signal)
    public bool HideText;

    public static GridCellStyle None => new()
    {
        Bar = double.NaN,
        Icon = -1
    };

    public readonly bool IsEmpty => Back.IsEmpty && Fore.IsEmpty && Font == FontStyle.Regular && double.IsNaN(Bar) && Icon < 0;
}
