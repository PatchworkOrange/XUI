namespace XUI.Spreadsheet;

public sealed record CellStyle
{
    public string NumberFormat { get; set; } = "General";

    public bool Bold
 { get; set; }

    public bool Italic
 { get; set; }

    public bool Underline
 { get; set; }

    public bool Strikeout
 { get; set; }

    public Color ForeColor
 { get; set; }

    public Color BackColor
 { get; set; }

    public CellHAlign HAlign
 { get; set; }

    public CellVAlign VAlign { get; set; } = CellVAlign.Center;

    public bool Wrap
 { get; set; }

    public bool Border
 { get; set; }

    public float FontSize
 { get; set; }

    public static readonly CellStyle Default = new CellStyle();
}
