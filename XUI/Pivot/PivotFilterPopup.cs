using XUI.Controls;
using XUI.Grid;
using XUI.Theming;

namespace XUI.Pivot;

/// <summary>
/// A field's value filter: sort, search, checklist with row counts, clear.
/// </summary>
internal sealed class PivotFilterPopup : ToolStripDropDown
{
    private readonly XPivotGrid _grid;
    private readonly PivotField _field;
    private readonly GridFilterPopup.ValueList _list;
    private readonly XTextBox _search;

    public PivotFilterPopup(XPivotGrid grid, PivotField field)
    {
        _grid = grid;
        _field = field;
        AutoSize = false;
        Padding = Padding.Empty;
        DropShadowEnabled = true;
        int S(int v) => (int)Math.Round(v * grid.DeviceDpi / 96f);
        var t = ThemeManager.Current;
        var panel = new XPanel
        {
            Size = new Size(S(270), S(400)),
            CornerRadius = 0,
            Padding = new Padding(S(8)),
            BorderColor = t.MenuBorder,
            FillColor = t.MenuBack
        };
        XButton Btn(string text, int y) => new()
        {
            Text = text,
            Style = ButtonStyle.Subtle,
            BorderWidth = 0,
            TextAlign = ContentAlignment.MiddleLeft,
            Bounds = new Rectangle(S(8), y, S(254), S(30))
        };
        var asc = Btn("Sort A → Z", S(8));
        var desc = Btn("Sort Z → A", S(38));
        var clear = Btn($"Clear filter from \"{field.DisplayCaption}\"", S(68));
        asc.Enabled = desc.Enabled = field.AllowSort && field.Area is PivotArea.Row or PivotArea.Column;
        clear.Enabled = field.IsFiltered;
        asc.Click += (_, _) =>
        {
            Close();
            field.SortBySummary = "";
            field.SortOrder = PivotSortOrder.Ascending;
        };
        desc.Click += (_, _) =>
        {
            Close();
            field.SortBySummary = "";
            field.SortOrder = PivotSortOrder.Descending;
        };
        clear.Click += (_, _) =>
        {
            Close();
            field.FilterValues = null;
        };
        _search = new XTextBox
        {
            PlaceholderText = "Search values",
            ShowClearButton = true,
            Bounds = new Rectangle(S(8), S(104), S(254), S(32))
        };
        var counts = new Dictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
        if (grid.List != null)
        {
            foreach (var row in grid.List)
            {
                if (row != null)
                {
                    var s = field.FormatValue(field.GroupValue(field.RawValue(row)));
                    counts[s] = counts.GetValueOrDefault(s) + 1;
                }
            }
        }

        var chosen = field.FilterValues;
        var items = grid
            .AllValueTexts(field)
            .Select(v => new GridFilterPopup.ValueItem(v, counts.GetValueOrDefault(v), chosen == null || chosen.Contains(v)))
            .ToList();
        _list = new GridFilterPopup.ValueList(items) { Bounds = new Rectangle(S(8), S(142), S(254), S(206)) };
        _search.TextChanged += (_, _) => _list.Filter = _search.Text;
        var ok = new XButton
        {
            Text = "OK",
            Style = ButtonStyle.Primary,
            Bounds = new Rectangle(S(108), S(358), S(74), S(32))
        };
        var cancel = new XButton
        {
            Text = "Cancel",
            Bounds = new Rectangle(S(188), S(358), S(74), S(32))
        };
        ok.Click += (_, _) => Apply();
        cancel.Click += (_, _) => Close();
        _search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Apply();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };
        panel.Controls.AddRange([asc, desc, clear, _search, _list, ok, cancel]);
        Items.Add(new ToolStripControlHost(panel)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false,
            Size = panel.Size
        });
        Size = panel.Size;
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _search.Focus();
    }

    private void Apply()
    {
        bool all = _list.Filter.Length == 0 && _list.AllChecked;
        var chosen = _list.CheckedVisible().ToList();
        Close();
        _field.FilterValues = all ? null : chosen;
    }

    protected override void OnClosed(ToolStripDropDownClosedEventArgs e)
    {
        base.OnClosed(e);
        BeginInvoke(Dispose);
    }
}
