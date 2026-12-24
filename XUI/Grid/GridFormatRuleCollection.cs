using System.Collections.ObjectModel;
using System.Globalization;

namespace XUI.Grid;

public sealed class GridFormatRuleCollection : Collection<GridFormatRule>
{
    private readonly XGrid _grid;

    internal GridFormatRuleCollection(XGrid grid) => _grid = grid;

    public GridFormatRule Add(string fieldName, GridFormatRuleKind kind)
    {
        var r = new GridFormatRule(fieldName, kind);
        Add(r);
        return r;
    }

    /// <summary>
    /// Highlight cells where the value compares to <paramref name="value"/> (Between needs <paramref name="value2"/>).
    /// </summary>
    public GridFormatRule AddHighlight(
        string fieldName,
        GridFormatOperator op,
        object value,
        Color back,
        Color fore = default,
        object? value2 = null)
    {
        var r = new GridFormatRule(fieldName, GridFormatRuleKind.CellValue)
        {
            Operator = op,
            Value1 = Invariant(value),
            Value2 = value2 == null ? "" : Invariant(value2),
            BackColor = back,
            ForeColor = fore
        };
        Add(r);
        return r;
    }

    public GridFormatRule AddDataBar(string fieldName, Color barColor = default)
    {
        var r = new GridFormatRule(fieldName, GridFormatRuleKind.DataBar) { BarColor = barColor };
        Add(r);
        return r;
    }

    public GridFormatRule AddColorScale(string fieldName, GridColorScaleStyle style = GridColorScaleStyle.Sequential)
    {
        var r = new GridFormatRule(fieldName, GridFormatRuleKind.ColorScale) { ScaleStyle = style };
        Add(r);
        return r;
    }

    public GridFormatRule AddIconSet(string fieldName, GridIconSet icons = GridIconSet.Arrows, bool reverse = false)
    {
        var r = new GridFormatRule(fieldName, GridFormatRuleKind.IconSet)
        {
            IconSet = icons,
            ReverseIcons = reverse
        };
        Add(r);
        return r;
    }

    private static string Invariant(object v) => v is DateTime d
        ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
        : Convert.ToString(v, CultureInfo.InvariantCulture) ?? "";

    protected override void InsertItem(int index, GridFormatRule item)
    {
        item.Grid = _grid;
        base.InsertItem(index, item);
        _grid.OnRulesChanged();
    }

    protected override void SetItem(int index, GridFormatRule item)
    {
        this[index].Grid = null;
        item.Grid = _grid;
        base.SetItem(index, item);
        _grid.OnRulesChanged();
    }

    protected override void RemoveItem(int index)
    {
        this[index].Grid = null;
        base.RemoveItem(index);
        _grid.OnRulesChanged();
    }

    protected override void ClearItems()
    {
        foreach (var r in this)
        {
            r.Grid = null;
        }

        base.ClearItems();
        _grid.OnRulesChanged();
    }
}
