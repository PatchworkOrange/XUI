using XUI.Forms;

namespace XUI.Pivot;

/// <summary>
/// The field list: every field with a check box, and the four areas (Filters, Columns, Rows, Values). Drag fields
/// between the boxes or to and from the pivot itself; double-click an area field to take it out.
/// </summary>
internal sealed partial class PivotFieldListForm : XForm
{
    private readonly XPivotGrid _pivot = null!;

    public PivotFieldListForm()
    {
        InitializeComponent();
    }

    public PivotFieldListForm(XPivotGrid pivot)
        : this()
    {
        _pivot = pivot;
        Font = pivot.Font;
        foreach (var b in new[] { _all, _filters, _columns, _rows, _values })
        {
            b.Pivot = pivot;
        }
    }

    private void Search_TextChanged(object? sender, EventArgs e)
    {
        _all.Search = _search.Text;
    }

    private void PivotFieldListForm_Load(object? sender, EventArgs e)
    {
        if (_pivot == null)
        {
            return;
        }

        // beside the pivot, inside the screen
        var r = _pivot.RectangleToScreen(_pivot.ClientRectangle);
        var wa = Screen.FromControl(_pivot).WorkingArea;
        int x = r.Right - Width - LogicalToDeviceUnits(12);
        if (x < wa.Left)
        {
            x = wa.Left;
        }

        Location = new Point(x, Math.Max(wa.Top, r.Top + LogicalToDeviceUnits(12)));
    }

    public void Reload()
    {
        foreach (var b in new[] { _all, _filters, _columns, _rows, _values })
        {
            b.Reload();
        }
    }
}
