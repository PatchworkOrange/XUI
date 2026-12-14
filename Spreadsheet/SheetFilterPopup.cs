using XUI.Controls;
using XUI.Grid;
using XUI.Theming;

namespace XUI.Spreadsheet;

internal sealed class SheetFilterPopup : ToolStripDropDown
{
    private readonly XSpreadsheet _sheet;

    private readonly int _col;

    private readonly GridFilterPopup.ValueList _list;

    private readonly XTextBox _search;

    private const string Blanks = "(Blanks)";

    public SheetFilterPopup(XSpreadsheet sheet, int col)
    {
        SheetFilterPopup sheetFilterPopup = this;
        _sheet = sheet;
        _col = col;
        AutoSize = false;
        Padding = Padding.Empty;
        DropShadowEnabled = true;
        XTheme current = ThemeManager.Current;
        Worksheet sheet2 = sheet.Sheet;
        CellRange value = sheet2.AutoFilterRange.Value;
        string text = sheet2.GetText(new CellAddress(value.Top, col));
        if (text.Length == 0)
        {
            text = "column " + CellAddress.ColumnName(col);
        }

        XPanel xPanel = new XPanel
        {
            Size = new Size(S(270), S(400)),
            CornerRadius = 0,
            Padding = new Padding(S(8)),
            BorderColor = current.MenuBorder,
            FillColor = current.MenuBack
        };
        XButton xButton = Btn("Sort A → Z", S(8));
        XButton xButton2 = Btn("Sort Z → A", S(38));
        XButton xButton3 = Btn("Clear filter from \"" + text + "\"", S(68));
        xButton3.Enabled = sheet2.ColumnFilters.ContainsKey(col);
        xButton.Enabled = (xButton2.Enabled = !sheet.ReadOnly);
        xButton.Click += (object? _, EventArgs _) =>
        {
            sheetFilterPopup.Close();
            sheet.SortFilterColumn(col, ascending: true);
        };
        xButton2.Click += (object? _, EventArgs _) =>
        {
            sheetFilterPopup.Close();
            sheet.SortFilterColumn(col, ascending: false);
        };
        xButton3.Click += (object? _, EventArgs _) =>
        {
            sheetFilterPopup.Close();
            sheet.FilterColumn(col, null);
        };
        _search = new XTextBox
        {
            PlaceholderText = "Search values",
            ShowClearButton = true,
            Bounds = new Rectangle(S(8), S(104), S(254), S(32))
        };
        int num = sheet2.FilterBottom();
        Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.CurrentCultureIgnoreCase);
        for (int num2 = value.Top + 1; num2 <= num; num2++)
        {
            string text2 = sheet2.GetText(new CellAddress(num2, col));
            counts[text2] = counts.GetValueOrDefault(text2) + 1;
        }

        sheet2.ColumnFilters.TryGetValue(col, out HashSet<string> chosen);
        List<GridFilterPopup.ValueItem> items = (from v in sheet2.FilterValues(col)
                                                 select new GridFilterPopup.ValueItem(
                                                     (v.Length == 0) ? "(Blanks)" : v,
                                                     counts.GetValueOrDefault(v),
                                                     chosen == null || chosen.Contains(v))).ToList();
        _list = new GridFilterPopup.ValueList(items)
        {
            Bounds = new Rectangle(S(8), S(142), S(254), S(206))
        };
        _search.TextChanged += (object? _, EventArgs _) =>
        {
            sheetFilterPopup._list.Filter = sheetFilterPopup._search.Text;
        };
        XButton xButton4 = new XButton
        {
            Text = "OK",
            Style = ButtonStyle.Primary,
            Bounds = new Rectangle(S(108), S(358), S(74), S(32)),
            Enabled = !sheet.ReadOnly
        };
        XButton xButton5 = new XButton
        {
            Text = "Cancel",
            Bounds = new Rectangle(S(188), S(358), S(74), S(32))
        };
        xButton4.Click += (object? _, EventArgs _) =>
        {
            sheetFilterPopup.Apply();
        };
        xButton5.Click += (object? _, EventArgs _) =>
        {
            sheetFilterPopup.Close();
        };
        _search.KeyDown += (object? _, KeyEventArgs e) =>
        {
            if (e.KeyCode == Keys.Return)
            {
                e.SuppressKeyPress = true;
                sheetFilterPopup.Apply();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                sheetFilterPopup.Close();
            }
        };
        xPanel.Controls.AddRange(xButton, xButton2, xButton3, _search, _list, xButton4, xButton5);
        Items.Add(new ToolStripControlHost(xPanel)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false,
            Size = xPanel.Size
        });
        Size = xPanel.Size;
        XButton Btn(string text3, int y)
        {
            return new XButton
            {
                Text = text3,
                Style = ButtonStyle.Subtle,
                BorderWidth = 0,
                TextAlign = ContentAlignment.MiddleLeft,
                Bounds = new Rectangle(S(8), y, S(254), S(30))
            };
        }

        int S(int v)
        {
            return (int)Math.Round((float)(v * sheet.DeviceDpi) / 96f);
        }
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        _search.Focus();
    }

    private void Apply()
    {
        bool flag = _list.Filter.Length == 0 && _list.AllChecked;
        List<string> list = (from v in _list.CheckedVisible()
                             select (v == "(Blanks)") ? "" : v).ToList();
        Close();
        _sheet.FilterColumn(_col, flag ? null : list);
    }

    protected override void OnClosed(ToolStripDropDownClosedEventArgs e)
    {
        base.OnClosed(e);
        BeginInvoke(Dispose);
    }
}
