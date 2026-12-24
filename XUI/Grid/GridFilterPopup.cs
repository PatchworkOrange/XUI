using XUI.Controls;
using XUI.Theming;

namespace XUI.Grid;

/// <summary>
/// Excel-style column filter: sort, search, value checklist with counts, clear.
/// </summary>
internal sealed partial class GridFilterPopup : ToolStripDropDown
{
    private readonly XGrid _grid;
    private readonly XGridColumn _column;
    private readonly ValueList _list;
    private readonly XTextBox _search;
    private readonly ToolStripControlHost _host;

    public GridFilterPopup(XGrid grid, XGridColumn column)
    {
        _grid = grid;
        _column = column;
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

        var sortAsc = new XButton
        {
            Text = "Sort A → Z",
            Style = ButtonStyle.Subtle,
            BorderWidth = 0,
            TextAlign = ContentAlignment.MiddleLeft,
            Bounds = new Rectangle(S(8), S(8), S(254), S(30))
        };
        var sortDesc = new XButton
        {
            Text = "Sort Z → A",
            Style = ButtonStyle.Subtle,
            BorderWidth = 0,
            TextAlign = ContentAlignment.MiddleLeft,
            Bounds = new Rectangle(S(8), S(38), S(254), S(30))
        };
        var clear = new XButton
        {
            Text = $"Clear filter from \"{column.DisplayCaption}\"",
            Style = ButtonStyle.Subtle,
            BorderWidth = 0,
            TextAlign = ContentAlignment.MiddleLeft,
            Enabled = column.IsFiltered,
            Bounds = new Rectangle(S(8), S(68), S(254), S(30))
        };
        sortAsc.Enabled = sortDesc.Enabled = column.AllowSort && grid.AllowSorting;
        sortAsc.Click += (_, _) =>
        {
            grid.SortBy(column, GridSortOrder.Ascending);
            Close();
        };
        sortDesc.Click += (_, _) =>
        {
            grid.SortBy(column, GridSortOrder.Descending);
            Close();
        };
        clear.Click += (_, _) =>
        {
            grid.BeginUpdate();
            column.FilterText = "";
            column.FilterValues = null;
            grid.EndUpdate();
            Close();
        };

        _search = new XTextBox
        {
            PlaceholderText = "Search values",
            ShowClearButton = true,
            Bounds = new Rectangle(S(8), S(104), S(254), S(32))
        };
        var items = grid.DistinctValues(column);
        var selected = column.FilterValues;
        _list = new ValueList(items.Select(i => new ValueItem(i.Text, i.Count, selected == null || selected.Contains(i.Text))).ToList())
        {
            Bounds = new Rectangle(S(8), S(142), S(254), S(206)),
        };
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

        panel.Controls.AddRange([sortAsc, sortDesc, clear, _search, _list, ok, cancel]);
        _host = new ToolStripControlHost(panel)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false,
            Size = panel.Size
        };
        Items.Add(_host);
        Size = panel.Size;
        _search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                Apply();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _search.Focus();
    }

    private void Apply()
    {
        var chosen = _list.CheckedVisible().ToList();
        bool all = _list.Filter.Length == 0 && _list.AllChecked;
        _column.FilterValues = all ? null : chosen;
        Close();
    }

    protected override void OnClosed(ToolStripDropDownClosedEventArgs e)
    {
        base.OnClosed(e);
        BeginInvoke(Dispose);
    }
}
