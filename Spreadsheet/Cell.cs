namespace XUI.Spreadsheet;

public sealed class Cell
{
    internal object? _value;

    internal string? _formula;

    internal Node? Tree;

    internal int CalcGen = -1;

    internal bool Calculating;

    public object? Value => _value;

    public string? Formula => _formula;

    public CellStyle Style { get; internal set; } = CellStyle.Default;

    internal bool IsEmpty => _formula == null && _value == null && (object)Style == CellStyle.Default;

    internal Cell Clone()
    {
        return new Cell
        {
            _value = _value,
            _formula = _formula,
            Tree = Tree,
            Style = Style
        };
    }
}
