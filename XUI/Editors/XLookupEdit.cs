using System.Collections;
using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Grid;

namespace XUI.Editors;

/// <summary>
/// Searchable drop-down for picking from a data source. The drop-down is an <see cref="XGrid"/> (multiple
/// columns, sorting, search highlighting). Single select (SelectedValue) or MultiSelect with check boxes
/// (SelectedValues). Typing opens the drop-down with the search pre-filled.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(SelectedValueChanged)), DefaultProperty(nameof(DataSource))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(DataSource), nameof(DisplayMember), nameof(ValueMember), nameof(PopupColumns), nameof(MultiSelect), nameof(NullText))]
[Description("Searchable multi-column drop-down (lookup / checked combo).")]
public class XLookupEdit : XEditBase
{
    private object? _dataSource;
    private IList? _list;
    private PropertyDescriptorCollection _props = PropertyDescriptorCollection.Empty;
    private string _displayMember = "";
    private string _valueMember = "";
    private string _nullText = "";
    private string[] _columns = [];
    private bool _multi;
    private object? _selectedValue;
    private readonly List<object?> _selectedValues = [];
    private int _popupHeight = 280;
    private int _popupWidth;
    private string _seed = "";

    public XLookupEdit()
    {
        Cursor = Cursors.Default;
    }

    protected override Size DefaultSize => new(220, 34);
    protected override int ButtonCount => 1;
    protected override bool CreatesPopup => true;
    protected override bool AllowTextEdit => false;

    public event EventHandler? SelectedValueChanged;

    #region Properties

    [Category("Data"), DefaultValue(null), AttributeProvider(typeof(IListSource)), RefreshProperties(RefreshProperties.Repaint)]
    public object? DataSource
    {
        get => _dataSource;
        set
        {
            _dataSource = value;
            _list = value == null ? null : ListBindingHelper.GetList(value, "") as IList ?? (value as IEnumerable)?.Cast<object>().ToList();
            _props = _list != null ? ListBindingHelper.GetListItemProperties(_list) : PropertyDescriptorCollection.Empty;
            RefreshText();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Property shown in the edit box. Empty = ToString().")]
    public string DisplayMember
    {
        get => _displayMember;
        set
        {
            _displayMember = value ?? "";
            RefreshText();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Property used as SelectedValue. Empty = the item itself.")]
    public string ValueMember
    {
        get => _valueMember;
        set => _valueMember = value ?? "";
    }

    [Category("Data"), Description("Columns shown in the drop-down. Empty = DisplayMember (or all columns).")]
    public string[] PopupColumns
    {
        get => _columns;
        set => _columns = value ?? [];
    }

    private bool ShouldSerializePopupColumns() => _columns.Length > 0;
    private void ResetPopupColumns() => _columns = [];

    [Category("Behavior"), DefaultValue(false), Description("Check several items (SelectedValues).")]
    public bool MultiSelect
    {
        get => _multi;
        set
        {
            _multi = value;
            RefreshText();
        }
    }

    [Category("Appearance"), DefaultValue(""), Localizable(true), Description("Text shown when nothing is selected.")]
    public string NullText
    {
        get => _nullText;
        set
        {
            _nullText = value ?? "";
            ((TextBox)Box).PlaceholderText = _nullText;
        }
    }

    [Category("Layout"), DefaultValue(280)]
    public int PopupHeight
    {
        get => _popupHeight;
        set => _popupHeight = Math.Clamp(value, 80, 1200);
    }

    [Category("Layout"), DefaultValue(0), Description("0 = editor width.")]
    public int PopupWidth
    {
        get => _popupWidth;
        set => _popupWidth = Math.Max(0, value);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedValue
    {
        get => _selectedValue;
        set
        {
            if (Equals(_selectedValue, value))
            {
                return;
            }

            _selectedValue = value;
            RefreshText();
            SelectedValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem => _list == null ? null : _list.Cast<object?>().FirstOrDefault(i => Equals(ValueOf(i), _selectedValue));

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<object?> SelectedValues
    {
        get => _selectedValues;
        set
        {
            _selectedValues.Clear();
            _selectedValues.AddRange(value ?? []);
            RefreshText();
            SelectedValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    #endregion

    private object? Member(object? item, string member)
    {
        if (item == null || member.Length == 0)
        {
            return item;
        }

        var pd = _props.Find(member, true) ?? TypeDescriptor.GetProperties(item).Find(member, true);
        return pd?.GetValue(item);
    }

    private object? ValueOf(object? item) => Member(item, _valueMember);
    private string DisplayOf(object? item) => Convert.ToString(Member(item, _displayMember)) ?? "";

    private void RefreshText()
    {
        if (_list == null)
        {
            SetBoxText("");
            return;
        }

        var items = _list.Cast<object?>();
        string text = _multi
            ? string.Join(", ", items.Where(i => _selectedValues.Contains(ValueOf(i))).Select(DisplayOf))
            : items.FirstOrDefault(i => Equals(ValueOf(i), _selectedValue)) is { } sel ? DisplayOf(sel) : "";
        SetBoxText(text);
        Box.Select(0, 0); // show the start of long multi-select text
        Invalidate();
    }

    protected override void PaintButton(Graphics g, int index, Rectangle b, Color glyph, bool hot, bool pressed) =>
        Painter.Chevron(g, glyph, b, S(8f), IsDropDownOpen ? ArrowDirection.Up : ArrowDirection.Down, S(1.4f));

    protected override void OnButtonClick(int index) => ToggleDropDown();
    protected override void OnBodyClick(Point p) => ToggleDropDown();

    protected override void OnBoxKeyPress(KeyPressEventArgs e)
    {
        if (!char.IsControl(e.KeyChar))
        {
            _seed = e.KeyChar.ToString();
            ShowDropDown();
            e.Handled = true;
            return;
        }

        base.OnBoxKeyPress(e);
    }

    protected override void OnBoxKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Down or Keys.Enter && !IsDropDownOpen)
        {
            ShowDropDown();
            e.SuppressKeyPress = true;
            return;
        }

        if (e.KeyCode == Keys.Delete && !_multi)
        {
            SelectedValue = null;
            e.SuppressKeyPress = true;
            return;
        }

        base.OnBoxKeyDown(e);
    }

    protected override Control? CreatePopupContent()
    {
        if (_list == null)
        {
            return null;
        }

        var t = Theme;
        int w = Math.Max(Width, S(_popupWidth));
        int h = S(_popupHeight);
        var panel = new XPanel
        {
            Size = new Size(w, h),
            CornerRadius = 0,
            Padding = new Padding(1),
            BorderColor = t.MenuBorder,
            FillColor = t.MenuBack
        };
        var search = new XTextBox
        {
            PlaceholderText = "Search...",
            ShowClearButton = true,
            Bounds = new Rectangle(S(6), S(6), w - S(12), S(32)),
            Text = _seed
        };
        _seed = "";
        var grid = new XGrid
        {
            Bounds = new Rectangle(1, S(44), w - 2, h - S(44) - (_multi ? S(44) : 1)),
            AutoGenerateColumns = false,
            ReadOnly = !_multi,
            ShowHeaderFilterButtons = false,
            ColumnAutoWidth = true,
            MultiSelect = false,
            RowHeight = 28,
            HeaderHeight = 30,
            GridLines = GridLineStyle.None,
            ShowDetails = false,
        };
        grid.BeginUpdate();
        HashSet<object?> checkedSet = [.. _selectedValues];
        if (_multi)
        {
            var chk = grid.Columns.Add("", " ", 34);
            chk.Kind = GridColumnKind.CheckBox;
            chk.AllowSort = chk.AllowFilter = chk.AllowGroup = false;
            grid.CellValueNeeded += (_, e) =>
            {
                if (e.Column == chk)
                {
                    e.Value = checkedSet.Contains(ValueOf(grid.GetRow(e.RowIndex)));
                }
            };
            grid.CellValuePushed += (_, e) =>
            {
                if (e.Column != chk)
                {
                    return;
                }

                var v = ValueOf(grid.GetRow(e.RowIndex));
                if (e.Value is true)
                {
                    checkedSet.Add(v);
                }
                else
                {
                    checkedSet.Remove(v);
                }

                grid.Invalidate();
            };
        }

        var cols = _columns.Length > 0
            ? _columns
            : _displayMember.Length > 0
                ? [_displayMember]
                : _props.Cast<PropertyDescriptor>().Where(p => p.IsBrowsable).Select(p => p.Name).Take(6).ToArray();
        if (cols.Length == 0)
        {
            grid.Columns.Add("", "Item").ReadOnly = true;
        }

        foreach (var c in cols)
        {
            grid.Columns.Add(c).ReadOnly = true;
        }

        grid.EndUpdate();
        if (cols.Length == 0)
        {
            grid.CellValueNeeded += (_, e) =>
            {
                if (e.Column?.Caption == "Item")
                {
                    e.Value = grid.GetRow(e.RowIndex)?.ToString();
                }
            };
        }

        grid.DataSource = _list;
        grid.SearchText = search.Text;
        if (!_multi && SelectedItem is { } cur)
        {
            grid.FocusedRowIndex = _list.IndexOf(cur);
        }

        void Choose()
        {
            if (_multi)
            {
                return;
            }

            int r = grid.FocusedRowIndex;
            if (r >= 0)
            {
                SelectedValue = ValueOf(grid.GetRow(r));
            }

            CloseDropDown();
        }

        search.TextChanged += (_, _) =>
        {
            grid.SearchText = search.Text;
            if (grid.VisibleRowIndexes.Count > 0)
            {
                grid.FocusedRowIndex = grid.VisibleRowIndexes[0];
            }
        };
        search.KeyDown += (_, e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.Down or Keys.Up:
                    var rows = grid.VisibleRowIndexes;
                    if (rows.Count == 0)
                    {
                        break;
                    }

                    int pos = rows.ToList().IndexOf(grid.FocusedRowIndex);
                    pos = Math.Clamp(pos + (e.KeyCode == Keys.Down ? 1 : -1), 0, rows.Count - 1);
                    grid.FocusedRowIndex = rows[pos];
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Space when _multi && grid.FocusedRowIndex >= 0 && search.Text.Length == 0:
                    var v = ValueOf(grid.GetRow(grid.FocusedRowIndex));
                    if (!checkedSet.Remove(v))
                    {
                        checkedSet.Add(v);
                    }

                    grid.Invalidate();
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Enter:
                    if (_multi)
                    {
                        SelectedValues = checkedSet.ToList();
                        CloseDropDown();
                    }
                    else
                    {
                        Choose();
                    }

                    e.SuppressKeyPress = true;
                    break;
                case Keys.Escape:
                    CloseDropDown();
                    e.SuppressKeyPress = true;
                    break;
            }
        };
        if (!_multi)
        {
            grid.CellClick += (_, _) => grid.BeginInvoke(Choose);
        }

        panel.Controls.Add(search);
        panel.Controls.Add(grid);
        if (_multi)
        {
            var ok = new XButton
            {
                Text = "OK",
                Style = ButtonStyle.Primary,
                Bounds = new Rectangle(w - S(160), h - S(40), S(74), S(32))
            };
            var clear = new XButton
            {
                Text = "Clear",
                Bounds = new Rectangle(w - S(80), h - S(40), S(74), S(32))
            };
            ok.Click += (_, _) =>
            {
                SelectedValues = checkedSet.ToList();
                CloseDropDown();
            };
            clear.Click += (_, _) =>
            {
                checkedSet.Clear();
                grid.Invalidate();
            };
            panel.Controls.Add(ok);
            panel.Controls.Add(clear);
        }

        panel.HandleCreated += (_, _) => panel.BeginInvoke(() =>
        {
            search.Focus();
            search.SelectionStart = search.Text.Length;
        });
        return panel;
    }
}
