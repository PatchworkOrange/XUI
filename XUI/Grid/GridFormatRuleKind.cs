namespace XUI.Grid;

public enum GridFormatRuleKind
{
    /// <summary>
    /// Compare the value: Operator with Value1 (and Value2 for Between).
    /// </summary>
    CellValue,
    /// <summary>
    /// The Count highest values (or Count percent with Percent).
    /// </summary>
    TopN,
    BottomN,
    AboveAverage,
    BelowAverage,
    /// <summary>
    /// Values that occur more than once.
    /// </summary>
    Duplicate,
    /// <summary>
    /// Values that occur once.
    /// </summary>
    Unique,
    /// <summary>
    /// Text containing <see cref="GridFormatRule.Text"/> (case-insensitive).
    /// </summary>
    ContainsText,
    /// <summary>
    /// A bar in the cell sized by the value (bars grow from zero when the column has negatives).
    /// </summary>
    DataBar,
    /// <summary>
    /// Cell color from a sequential or diverging scale.
    /// </summary>
    ColorScale,
    /// <summary>
    /// An icon by where the value falls in the column's range.
    /// </summary>
    IconSet,
    /// <summary>
    /// Your own test: <see cref="GridFormatRule.Condition"/> (code only).
    /// </summary>
    Custom,
}
