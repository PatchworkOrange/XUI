namespace XUI.Pivot;

/// <summary>
/// Change how a cell is drawn: text, colors, bold.
/// </summary>
public class PivotCellFormattingEventArgs(PivotCellInfo cell, string text) : PivotCellEventArgs(cell)
{
    public string Text { get; set; } = text;

    public Color BackColor
 { get; set; }

    public Color ForeColor
 { get; set; }

    public bool? Bold
 { get; set; }
}
