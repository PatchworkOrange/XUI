using XUI.Forms;
using XUI.Grid;

namespace XUI.Pivot;

/// <summary>
/// The source rows behind one pivot cell, in a grid.
/// </summary>
internal sealed partial class PivotDrillDownForm : XForm
{
    public PivotDrillDownForm()
    {
        InitializeComponent();
    }

    public PivotDrillDownForm(XPivotGrid pivot, PivotCellInfo cell, List<object> rows)
        : this()
    {
        var parts = new List<string>();
        if (!cell.RowLine.IsGrandTotal)
        {
            parts.Add(string.Join(" · ", cell.RowLine.Node.Values.Select((v, i) => pivot.Result.RowFields[i].FormatValue(v))));
        }

        if (!cell.ColumnLine.IsGrandTotal)
        {
            parts.Add(string.Join(" · ", cell.ColumnLine.Node.Values.Select((v, i) => pivot.Result.ColumnFields[i].FormatValue(v))));
        }

        string where = parts.Count == 0 ? "All rows" : string.Join(" · ", parts);
        Text = $"{where} — {rows.Count:N0} row{(rows.Count == 1 ? "" : "s")}";
        Font = pivot.Font;
        if (cell.DataField != null)
        {
            _summary.Text = $"{cell.DataField.DataCaption}: {cell.DataField.FormatData(cell.Value)}";
        }

        _grid.DataSource = rows;
    }

    internal XGrid Grid => _grid;
}
