namespace XUI.Spreadsheet;

public readonly record struct ConditionalResult(
    Color BackColor,
    Color ForeColor,
    bool? Bold,
    bool? Italic,
    float BarFraction,
    Color BarColor)
{
    public bool HasBar => BarFraction > 0f;
}
