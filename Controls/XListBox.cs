using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed, owner-draw-capable list box: single / multi / extended selection, a themed scroll bar, keyboard
/// navigation, hover tracking and optional per-item drawing. Timer-free, like the rest of the suite.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(SelectedIndexChanged)), DefaultProperty(nameof(Items))]
[Designer(typeof(XUI.Design.XListBoxDesigner))]
[Description("Themed list box with single/multi selection, a themed scroll bar, hover tracking and owner-draw support.")]
public class XListBox : XControl
{
    private readonly XScrollBar _bar = new()
    {
        Orientation = Orientation.Vertical,
        Visible = false
    };

    private readonly XListBoxItemCollection _items;
    private readonly List<int> _selected = [];
    private int _itemHeight = 26;
    private int _scroll;
    private int _hot = -1;
    private int _anchor = -1;
    private int _focusIndex = -1;
    private int _updating;
    private int _radius = 4; // kept for compat, prefer base CornerRadius
    private ListSelectionMode _mode = ListSelectionMode.One;
    private bool _hotTrack = true;
    private bool _barShown;
    private string _displayMember = "";
    private DrawMode _drawMode = DrawMode.Normal;

    public XListBox()
    {
        SetStyle(ControlStyles.Selectable | ControlStyles.UserMouse, true);
        TabStop = true;
        AnimationDuration = 0;
        _items = new XListBoxItemCollection(this);
        _bar.Scroll += (_, _) =>
        {
            _scroll = _bar.Value;
            Invalidate();
        };
        Controls.Add(_bar);
        Size = new Size(200, 150);
    }

    protected override Size DefaultSize => new(200, 150);

    #region Events

    [Category("Behavior"), Description("Raised when the selection changes.")]
    public event EventHandler? SelectedIndexChanged;

    [Category("Behavior"), Description("Raised on double-click or Enter on an item.")]
    public event EventHandler? ItemActivated;

    [Category("Behavior"), Description("Owner-draw an item. Set DrawMode to OwnerDrawFixed to use it.")]
    public event DrawItemEventHandler? DrawItem;

    #endregion

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    [Description("The items shown in the list (use at runtime; ItemsText populates this at design time).")]
    public XListBoxItemCollection Items => _items;

    [Category("Data"), DefaultValue(""), Localizable(true)]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Description("Items, one per line (design-time entry).")]
    public string ItemsText
    {
        get => string.Join(Environment.NewLine, _items.Cast<object?>().Select(GetItemText));
        set
        {
            _items.Clear();
            foreach (var line in (value ?? "").Replace("\r\n", "\n").Split('\n'))
            {
                if (line.Length > 0)
                {
                    _items.Add(line);
                }
            }

            ItemsChanged();
        }
    }

    [Category("Behavior"), DefaultValue(ListSelectionMode.One)]
    public ListSelectionMode SelectionMode
    {
        get => _mode;
        set
        {
            _mode = value;
            if (value == ListSelectionMode.None)
            {
                ClearSelectedCore();
            }
            else if (value == ListSelectionMode.One && _selected.Count > 1)
            {
                KeepOnly(_selected[^1]);
            }

            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(26)]
    public int ItemHeight
    {
        get => _itemHeight;
        set
        {
            _itemHeight = Math.Clamp(value, 8, 255);
            UpdateBar();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(4)]
    public override int CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Highlight the item under the pointer.")]
    public bool HotTracking
    {
        get => _hotTrack;
        set
        {
            _hotTrack = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(DrawMode.Normal), Description("OwnerDrawFixed raises DrawItem for each row.")]
    public DrawMode DrawMode
    {
        get => _drawMode;
        set
        {
            _drawMode = value;
            Invalidate();
        }
    }

    [Category("Data"), DefaultValue(""), Description("Property name read for each item's display text (blank = ToString).")]
    public string DisplayMember
    {
        get => _displayMember;
        set
        {
            _displayMember = value ?? "";
            Invalidate();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex
    {
        get => _selected.Count > 0 ? _selected[^1] : -1;
        set
        {
            if (value < -1 || value >= _items.Count)
            {
                value = -1;
            }

            if (value == -1)
            {
                ClearSelectedCore();
            }
            else
            {
                _selected.Clear();
                _selected.Add(value);
                _focusIndex = _anchor = value;
                EnsureVisible(value);
            }

            OnSelectedIndexChanged();
        }
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedItem
    {
        get => SelectedIndex >= 0 ? _items[SelectedIndex] : null;
        set => SelectedIndex = value == null ? -1 : _items.IndexOf(value);
    }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<int> SelectedIndices => _selected.OrderBy(i => i).ToList();

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<object?> SelectedItems => SelectedIndices.Select(i => _items[i]).ToList();

    #endregion

    #region Public API

    public void BeginUpdate() => _updating++;

    public void EndUpdate()
    {
        if (--_updating <= 0)
        {
            _updating = 0;
            UpdateBar();
            Invalidate();
        }
    }

    public bool GetSelected(int index) => _selected.Contains(index);

    public void SetSelected(int index, bool value)
    {
        if (index < 0 || index >= _items.Count || _mode == ListSelectionMode.None)
        {
            return;
        }

        bool changed = value ? (!_selected.Contains(index) && AddSel(index)) : _selected.Remove(index);
        if (value && _mode == ListSelectionMode.One)
        {
            KeepOnly(index);
        }

        if (changed)
        {
            _focusIndex = index;
            EnsureVisible(index);
            OnSelectedIndexChanged();
        }
    }

    public void ClearSelected()
    {
        if (_selected.Count > 0)
        {
            ClearSelectedCore();
            OnSelectedIndexChanged();
        }
    }

    public string GetItemText(object? item)
    {
        if (item == null)
        {
            return "";
        }

        if (_displayMember.Length > 0)
        {
            var p = TypeDescriptor.GetProperties(item)[_displayMember];
            if (p != null)
            {
                return p.GetValue(item)?.ToString() ?? "";
            }
        }

        return item.ToString() ?? "";
    }

    public int FindString(string s, int startAfter = -1)
    {
        if (_items.Count == 0 || string.IsNullOrEmpty(s))
        {
            return -1;
        }

        for (int k = 1; k <= _items.Count; k++)
        {
            int i = (startAfter + k) % _items.Count;
            if (GetItemText(_items[i]).StartsWith(s, StringComparison.CurrentCultureIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    #endregion

    #region Selection helpers

    private bool AddSel(int i)
    {
        if (!_selected.Contains(i))
        {
            _selected.Add(i);
            return true;
        }

        return false;
    }

    private void KeepOnly(int i)
    {
        _selected.Clear();
        _selected.Add(i);
    }

    private void ClearSelectedCore()
    {
        _selected.Clear();
        _focusIndex = _anchor = -1;
    }

    private void OnSelectedIndexChanged()
    {
        Invalidate();
        SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
    }

    internal void ItemsChanged()
    {
        _selected.RemoveAll(i => i >= _items.Count);
        if (_focusIndex >= _items.Count)
        {
            _focusIndex = _items.Count - 1;
        }

        if (_updating > 0)
        {
            return;
        }

        UpdateBar();
        Invalidate();
    }

    #endregion

    #region Geometry / scrolling

    private int RowH => Math.Max(1, S(_itemHeight));

    private int BarW => S(12);
    private int ContentH => _items.Count * RowH;
    private int ViewW => Math.Max(0, Width - (_barShown ? BarW : 0));

    private int IndexAt(Point p)
    {
        if (p.X < 0 || p.X >= ViewW || p.Y < 0 || p.Y >= Height)
        {
            return -1;
        }

        int i = (p.Y + _scroll) / RowH;
        return i >= 0 && i < _items.Count ? i : -1;
    }

    private Rectangle RowBounds(int index) => new(0, index * RowH - _scroll, ViewW, RowH);

    public void EnsureVisible(int index)
    {
        if (index < 0 || Height <= 0)
        {
            return;
        }

        int top = index * RowH;
        int bottom = top + RowH;
        if (top < _scroll)
        {
            _scroll = top;
        }
        else if (bottom > _scroll + Height)
        {
            _scroll = bottom - Height;
        }

        ClampScroll();
    }

    private void ClampScroll()
    {
        _scroll = Math.Clamp(_scroll, 0, Math.Max(0, ContentH - Height));
        if (_barShown)
        {
            _bar.Value = _scroll;
        }

        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        UpdateBar();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        UpdateBar();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        UpdateBar();
    }

    private void UpdateBar()
    {
        bool need = ContentH > Height;
        _barShown = _bar.Visible = need;
        if (need)
        {
            _bar.SetBounds(Width - BarW, 0, BarW, Height);
            _bar.Maximum = ContentH;
            _bar.LargeChange = Math.Max(1, Height);
            _bar.SmallChange = RowH;
        }

        ClampScroll();
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var rect = new RectangleF(0, 0, Width, Height);
        float radius = S((float)CornerRadius);
        Painter.FillShape(g, t.InputBack, rect, radius, CornerShape);

        if (_items.Count > 0)
        {
            int first = Math.Max(0, _scroll / RowH);
            int last = Math.Min(_items.Count - 1, (_scroll + Height) / RowH);
            for (int i = first; i <= last; i++)
            {
                PaintRow(g, i, t);
            }
        }

        if (_borderShow)
        {
            Painter.DrawShape(g, Focused ? t.BorderFocused.Or(t.Accent) : t.InputBorder, S(1f), rect, radius, CornerShape);
        }
    }

    private const bool _borderShow = true;

    private void PaintRow(Graphics g, int i, Theming.XTheme t)
    {
        var rc = RowBounds(i);
        bool sel = _selected.Contains(i);
        bool hot = _hotTrack && i == _hot && !sel;

        if (_drawMode == DrawMode.OwnerDrawFixed && DrawItem != null)
        {
            var state = DrawItemState.Default;
            if (sel)
            {
                state |= DrawItemState.Selected;
            }

            if (Focused && i == _focusIndex)
            {
                state |= DrawItemState.Focus;
            }

            var fore = sel ? (Focused ? t.AccentText : t.SelectionText) : t.Text;
            var back = sel ? (Focused ? t.Accent : t.Selection) : t.InputBack;
            var args = new DrawItemEventArgs(g, Font, rc, i, state, fore, back);
            args.DrawBackground();
            DrawItem(this, args);
            return;
        }

        if (sel)
        {
            var inner = Rectangle.Inflate(rc, -S(2), -S(1));
            Painter.FillShape(g, Focused ? t.Accent : t.Selection, inner, S(3), CornerShape);
        }
        else if (hot)
        {
            var inner = Rectangle.Inflate(rc, -S(2), -S(1));
            Painter.FillShape(g, t.SurfaceHover, inner, S(3), CornerShape);
        }

        var textRect = new Rectangle(rc.X + S(8), rc.Y, rc.Width - S(12), rc.Height);
        Color textColor = !Enabled ? t.TextDisabled : sel ? (Focused ? t.AccentText : t.SelectionText) : t.Text;
        TextRenderer.DrawText(g, GetItemText(_items[i]), Font, textRect, textColor,
            TextFormatFlags.VerticalCenter
                | TextFormatFlags.Left
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine);
    }

    #endregion

    #region Input

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = IndexAt(e.Location);
        if (h != _hot)
        {
            _hot = h;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hot != -1)
        {
            _hot = -1;
            Invalidate();
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button != MouseButtons.Left || _mode == ListSelectionMode.None)
        {
            return;
        }

        int i = IndexAt(e.Location);
        if (i < 0)
        {
            return;
        }

        switch (_mode)
        {
            case ListSelectionMode.One:
                KeepOnly(i);
                _anchor = _focusIndex = i;
                break;
            case ListSelectionMode.MultiSimple:
                if (!_selected.Remove(i))
                {
                    _selected.Add(i);
                }

                _focusIndex = i;
                break;
            case ListSelectionMode.MultiExtended when (ModifierKeys & Keys.Shift) != 0 && _anchor >= 0:
                SelectRange(_anchor, i, (ModifierKeys & Keys.Control) != 0);
                _focusIndex = i;
                break;
            case ListSelectionMode.MultiExtended when (ModifierKeys & Keys.Control) != 0:
                if (!_selected.Remove(i))
                {
                    _selected.Add(i);
                }

                _anchor = _focusIndex = i;
                break;
            case ListSelectionMode.MultiExtended:
                KeepOnly(i);
                _anchor = _focusIndex = i;
                break;
        }

        EnsureVisible(i);
        OnSelectedIndexChanged();
    }

    private void SelectRange(int from, int to, bool additive)
    {
        if (!additive)
        {
            _selected.Clear();
        }

        int a = Math.Min(from, to);
        int b = Math.Max(from, to);
        for (int k = a; k <= b; k++)
        {
            if (!_selected.Contains(k))
            {
                _selected.Add(k);
            }
        }
    }

    protected override void OnMouseDoubleClick(MouseEventArgs e)
    {
        base.OnMouseDoubleClick(e);
        if (IndexAt(e.Location) >= 0)
        {
            ItemActivated?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (!_barShown)
        {
            return;
        }

        _scroll -= Math.Sign(e.Delta) * RowH * 3;
        ClampScroll();
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Home or Keys.End or Keys.PageUp or Keys.PageDown
            || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_items.Count == 0 || _mode == ListSelectionMode.None)
        {
            return;
        }

        int page = Math.Max(1, Height / RowH);
        int cur = _focusIndex < 0 ? 0 : _focusIndex;
        int? next = e.KeyCode switch
        {
            Keys.Up => cur - 1,
            Keys.Down => _focusIndex < 0 ? 0 : cur + 1,
            Keys.Home => 0,
            Keys.End => _items.Count - 1,
            Keys.PageUp => cur - page,
            Keys.PageDown => cur + page,
            _ => null,
        };
        if (next is { } n)
        {
            n = Math.Clamp(n, 0, _items.Count - 1);
            if (_mode == ListSelectionMode.MultiExtended && e.Shift && _anchor >= 0)
            {
                SelectRange(_anchor, n, false);
            }
            else if (_mode != ListSelectionMode.MultiSimple)
            {
                KeepOnly(n);
                _anchor = n;
            }

            _focusIndex = n;
            EnsureVisible(n);
            OnSelectedIndexChanged();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Space && _mode is ListSelectionMode.MultiSimple or ListSelectionMode.MultiExtended && _focusIndex >= 0)
        {
            if (!_selected.Remove(_focusIndex))
            {
                _selected.Add(_focusIndex);
            }

            OnSelectedIndexChanged();
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Enter && _focusIndex >= 0)
        {
            ItemActivated?.Invoke(this, EventArgs.Empty);
            e.Handled = true;
        }
    }

    #endregion
}
