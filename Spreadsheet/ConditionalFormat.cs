namespace XUI.Spreadsheet;

public sealed record ConditionalFormat
{
    public CellRange Range
 { get; set; }

    public ConditionType Type
 { get; set; }

    public ValidationOperator Operator { get; set; } = ValidationOperator.Greater;

    public string Value1 { get; set; } = "";

    public string Value2 { get; set; } = "";

    public int Rank { get; set; } = 10;

    public bool Percent
 { get; set; }

    public Color BackColor
 { get; set; }

    public Color ForeColor
 { get; set; }

    public bool? Bold
 { get; set; }

    public bool? Italic
 { get; set; }

    public Color MinColor { get; set; } = Color.FromArgb(248, 105, 107);

    public Color MidColor { get; set; } = Color.FromArgb(255, 235, 132);

    public Color MaxColor { get; set; } = Color.FromArgb(99, 190, 123);

    public Color BarColor { get; set; } = Color.FromArgb(99, 142, 198);

    public bool StopIfTrue
 { get; set; }
}
