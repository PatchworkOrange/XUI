using System.ComponentModel;
using System.Drawing.Design;
using System.Globalization;
using System.Runtime.InteropServices;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// Themed property grid (like Visual Studio's): categorized or alphabetical, search, collapsible categories,
/// expandable values (Size, Font, Padding, ExpandableObjectConverter), modified values in bold, inline editing
/// through TypeConverters, check boxes for booleans, drop-down lists for enums and standard values, flag enums with
/// check boxes, the XUI color picker, any UITypeEditor (drop-down or dialog), Reset, multi-object editing and a
/// description pane.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(PropertyValueChanged)), DefaultProperty(nameof(PropertySort))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(PropertySort), nameof(ShowToolbar), nameof(ShowDescription), nameof(NameColumnRatio))]
[Description("Property grid with categories, search, inline editors, UITypeEditors and multi-select.")]
public partial class XPropertyGrid : XControl
{
    private object[] _objects = [];
    private readonly List<PropertyGridEntry> _entries = [];
    private readonly List<(PropertyGridEntry? Entry, string? Category)> _rows = [];
    private readonly HashSet<string> _collapsed = new(StringComparer.CurrentCulture);
    private readonly XScrollBar _vbar = new() { Orientation = Orientation.Vertical };

    private readonly XTextBox _search = new()
    {
        PlaceholderText = "Search properties",
        ShowClearButton = true
    };

    private PropertyGridSort _sort = PropertyGridSort.Categorized;
    private bool _showToolbar = true;
    private bool _showDescription = true;
    private int _descHeight = 76;
    private int _rowHeight = 28;
    private int _top;
    private float _ratio = 0.42f;
    private int _selected = -1;
    private int _hot = -1;
    private TextBox? _editor;
    private PropertyGridEntry? _editEntry;
    private string _error = "";
    private XEditBase.PopupHost? _popup;
    private bool _dropDownOpen;
    private Drag _drag;

    public XPropertyGrid()
    {
        SetStyle(ControlStyles.Selectable, true);
        _vbar.Scroll += (_, _) =>
        {
            _top = _vbar.Value;
            PositionEditor();
            Invalidate();
        };
        _vbar.Cursor = Cursors.Default;
        _search.TextChanged += (_, _) =>
        {
            CommitEdit();
            RebuildRows();
        };
        _search.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Down && _rows.Count > 0)
            {
                Focus();
                SelectRow(FirstEntryRow());
                e.SuppressKeyPress = true;
            }
        };
        Controls.Add(_vbar);
        Controls.Add(_search);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(320, 420);

    public event EventHandler<PropertyEntryEventArgs>? PropertyValueChanged;
    public event EventHandler? SelectedObjectsChanged;
    public event EventHandler? SelectedEntryChanged;

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object? SelectedObject
    {
        get => _objects.Length == 1 ? _objects[0] : null;
        set => SelectedObjects = value == null ? [] : [value];
    }

    /// <summary>
    /// Several objects: only properties they all share (and that allow merging) are shown; edits apply to all.
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public object[] SelectedObjects
    {
        get => _objects;
        set
        {
            CommitEdit();
            _objects = value?.Where(o => o != null).ToArray() ?? [];
            _selected = -1;
            _top = 0;
            _error = "";
            RebuildEntries();
            SelectedObjectsChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(PropertyGridSort.Categorized)]
    public PropertyGridSort PropertySort
    {
        get => _sort;
        set
        {
            _sort = value;
            RebuildRows();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("Sort buttons and the search box.")]
    public bool ShowToolbar
    {
        get => _showToolbar;
        set
        {
            _showToolbar = value;
            LayoutParts();
            RebuildRows();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("The description pane at the bottom.")]
    public bool ShowDescription
    {
        get => _showDescription;
        set
        {
            _showDescription = value;
            LayoutParts();
            Invalidate();
        }
    }

    [Category("Layout"), DefaultValue(76), Description("Height of the description pane (drag its edge).")]
    public int DescriptionHeight
    {
        get => _descHeight;
        set
        {
            _descHeight = Math.Clamp(value, 40, 400);
            LayoutParts();
            Invalidate();
        }
    }

    [Category("Layout"), DefaultValue(28)]
    public int RowHeight
    {
        get => _rowHeight;
        set
        {
            _rowHeight = Math.Clamp(value, 18, 60);
            LayoutParts();
            Invalidate();
        }
    }

    [Category("Layout"), DefaultValue(0.42f), Description("Name column width as a fraction (drag the divider).")]
    public float NameColumnRatio
    {
        get => _ratio;
        set
        {
            _ratio = Math.Clamp(value, 0.15f, 0.85f);
            PositionEditor();
            Invalidate();
        }
    }

    [Browsable(false)]
    public IReadOnlyList<PropertyGridEntry> Entries => _entries;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public PropertyGridEntry? SelectedEntry
    {
        get => _selected >= 0 && _selected < _rows.Count ? _rows[_selected].Entry : null;
        set
        {
            int i = _rows.FindIndex(r => r.Entry == value);
            if (i >= 0)
            {
                SelectRow(i);
            }
        }
    }

    #endregion

    #region Entries & rows

    private void RebuildEntries()
    {
        _entries.Clear();
        if (_objects.Length > 0)
        {
            var first = TypeDescriptor.GetProperties(_objects[0], [BrowsableAttribute.Yes]).Cast<PropertyDescriptor>();
            if (_objects.Length > 1)
            {
                var others = _objects.Skip(1).Select(o => TypeDescriptor.GetProperties(o, [BrowsableAttribute.Yes])).ToList();
                first = first.Where(pd => pd.Attributes[typeof(MergablePropertyAttribute)] is not MergablePropertyAttribute { AllowMerge: false }
                                           && others.All(p => p.Find(pd.Name, false) is { } q && q.PropertyType == pd.PropertyType));
            }

            foreach (var pd in first)
            {
                _entries.Add(new PropertyGridEntry(this, pd, null, _objects));
            }
        }

        RebuildRows();
    }

    private bool Matches(PropertyGridEntry e, string q) =>
        q.Length == 0 || e.Label.Contains(
            q,
            StringComparison.CurrentCultureIgnoreCase) || e.Name.Contains(q, StringComparison.OrdinalIgnoreCase)
        || e.Category.Contains(q, StringComparison.CurrentCultureIgnoreCase);

    private void RebuildRows()
    {
        var selectedEntry = SelectedEntry;
        _rows.Clear();
        string q = _showToolbar ? _search.Text.Trim() : "";
        var list = _entries.Where(e => Matches(e, q)).ToList();
        void AddEntry(PropertyGridEntry e)
        {
            _rows.Add((e, null));
            if (e.IsExpanded && e.IsExpandable)
            {
                foreach (var c in e.Children)
                {
                    AddEntry(c);
                }
            }
        }

        if (_sort == PropertyGridSort.Categorized)
        {
            foreach (var g in list.GroupBy(e => e.Category).OrderBy(g => g.Key, StringComparer.CurrentCulture))
            {
                _rows.Add((null, g.Key));
                if (_collapsed.Contains(g.Key) && q.Length == 0)
                {
                    continue;
                }

                foreach (var e in g.OrderBy(e => e.Label, StringComparer.CurrentCulture))
                {
                    AddEntry(e);
                }
            }
        }
        else
        {
            IEnumerable<PropertyGridEntry> items = _sort == PropertyGridSort.Alphabetical
                ? list.OrderBy(e => e.Label, StringComparer.CurrentCulture)
                : list;
            foreach (var e in items)
            {
                AddEntry(e);
            }
        }

        _selected = selectedEntry == null ? -1 : _rows.FindIndex(r => r.Entry == selectedEntry);
        UpdateScroll();
        Invalidate();
    }

    /// <summary>
    /// Re-reads every value (call after changing the objects in code).
    /// </summary>
    public void RefreshValues()
    {
        foreach (var e in _entries)
        {
            e.Refresh();
        }

        RebuildRows();
    }

    public void ExpandAll()
    {
        foreach (var e in _entries.SelectMany(Flatten))
        {
            if (e.IsExpandable)
            {
                e.IsExpanded = true;
            }
        }

        _collapsed.Clear();
        RebuildRows();
    }

    public void CollapseAll()
    {
        foreach (var e in _entries)
        {
            e.IsExpanded = false;
        }

        RebuildRows();
    }

    private static IEnumerable<PropertyGridEntry> Flatten(PropertyGridEntry e) => new[] { e }.Concat(e.IsExpanded
        ? e.Children.SelectMany(Flatten)
        : []);

    internal void OnEntryValueChanged(PropertyGridEntry entry, object? old)
    {
        _error = "";
        foreach (var e in _entries)
        {
            e.Refresh();
        }

        RebuildRows();
        PropertyValueChanged?.Invoke(this, new PropertyEntryEventArgs(entry, old));
    }

    internal object? GetServiceForEditors(Type t) => GetService(t);

    #endregion

    #region Layout

    private int ToolbarH => _showToolbar ? S(40) : 0;

    private int DescH => _showDescription ? S(_descHeight) : 0;
    private int RowH => S(_rowHeight);
    private Rectangle ListRect => new(0, ToolbarH, Width - (_vbar.Visible ? S(12) : 0), Math.Max(0, Height - ToolbarH - DescH));
    private int NameW => (int)(ListRect.Width * _ratio);
    private int Capacity => Math.Max(1, ListRect.Height / RowH);

    private Rectangle SortButton(int i) => new(S(6) + i * S(32), S(6), S(28), S(28));

    private void LayoutParts()
    {
        _search.Visible = _showToolbar;
        if (_showToolbar)
        {
            _search.SetBounds(S(6) + 2 * S(32) + S(6), S(5), Math.Max(S(40), Width - (S(6) + 2 * S(32) + S(12))), S(30));
        }

        UpdateScroll();
        PositionEditor();
    }

    private void UpdateScroll()
    {
        var lr = new Rectangle(0, ToolbarH, Width, Math.Max(0, Height - ToolbarH - DescH));
        int cap = Math.Max(1, lr.Height / RowH);
        _vbar.Visible = _rows.Count > cap;
        _vbar.SetBounds(Width - S(12), lr.Top, S(12), lr.Height);
        _vbar.Maximum = Math.Max(0, _rows.Count - 1);
        _vbar.LargeChange = cap;
        _top = Math.Clamp(_top, 0, Math.Max(0, _rows.Count - cap));
        _vbar.Value = _top;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        LayoutParts();
        Invalidate();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        LayoutParts();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        LayoutParts();
    }

    private Rectangle RowRect(int i) => new(0, ListRect.Top + (i - _top) * RowH, ListRect.Width, RowH);

    private Rectangle ValueRect(int i)
    {
        var r = RowRect(i);
        return Rectangle.FromLTRB(NameW + 1, r.Top, r.Right, r.Bottom);
    }

    private Rectangle ButtonRect(int i)
    {
        var v = ValueRect(i);
        return new Rectangle(v.Right - S(26), v.Top + S(2), S(24), v.Height - S(4));
    }

    private ButtonKind ButtonFor(PropertyGridEntry e)
    {
        if (e.IsReadOnly)
        {
            return ButtonKind.None;
        }

        if (IsBool(e))
        {
            return ButtonKind.None;
        }

        if (e.PropertyType == typeof(Color) || e.IsFlagsEnum)
        {
            return ButtonKind.List;
        }

        if (e.Editor is { } ed)
        {
            var style = ed.GetEditStyle(e.Context);
            if (style == UITypeEditorEditStyle.DropDown)
            {
                return ButtonKind.List;
            }

            if (style == UITypeEditorEditStyle.Modal)
            {
                return ButtonKind.Dialog;
            }
        }

        return e.StandardValues is { Count: > 0 } ? ButtonKind.List : ButtonKind.None;
    }

    private static bool IsBool(PropertyGridEntry e) => e.PropertyType == typeof(bool) || e.PropertyType == typeof(bool?);

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var surface = t.IsDark ? t.Window : t.Surface;
        using (var b = new SolidBrush(surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        if (_showToolbar)
        {
            PaintToolbar(g, t);
        }

        var list = ListRect;
        var state = g.Save();
        g.SetClip(list);
        var lineColor = ColorUtil.Blend(surface, t.Text, 0.08f);
        using var line = new Pen(lineColor);
        using var bold = new Font(Font, FontStyle.Bold);
        int nameW = NameW;
        bool focused = Focused || ContainsFocus;
        int last = Math.Min(_rows.Count - 1, _top + Capacity);
        for (int i = _top; i <= last; i++)
        {
            var r = RowRect(i);
            var (entry, cat) = _rows[i];
            if (cat != null)
            {
                using (var b = new SolidBrush(ColorUtil.Blend(surface, t.Text, t.IsDark ? 0.06f : 0.04f)))
                {
                    g.FillRectangle(b, r);
                }

                bool collapsed = _collapsed.Contains(cat) && _search.Text.Trim().Length == 0;
                Painter.Chevron(
                    g,
                    t.TextMuted,
                    new RectangleF(r.Left + S(4), r.Top, S(16f), r.Height),
                    S(7f),
                    collapsed ? ArrowDirection.Right : ArrowDirection.Down,
                    S(1.4f));
                if (i == _selected)
                {
                    Painter.FillShape(
                        g,
                        ColorUtil.WithAlpha(t.Accent, focused ? 60 : 30),
                        new RectangleF(r.Left + S(2), r.Top + S(2), r.Width - S(4), r.Height - S(4)),
                        S(4f),
                        CornerShape);
                }

                TextRenderer.DrawText(
                    g,
                    cat,
                    bold,
                    Rectangle.FromLTRB(r.Left + S(24), r.Top, r.Right - S(6), r.Bottom),
                    t.Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                continue;
            }

            var en = entry!;
            bool sel = i == _selected;
            var nameRect = Rectangle.FromLTRB(r.Left, r.Top, nameW, r.Bottom);
            if (sel)
            {
                using (var b = new SolidBrush(focused ? ColorUtil.WithAlpha(t.Accent, 70) : ColorUtil.WithAlpha(t.Text, 26)))
                {
                    g.FillRectangle(b, nameRect);
                }
            }
            else if (i == _hot)
            {
                using (var b = new SolidBrush(ColorUtil.WithAlpha(t.Text, 12)))
                {
                    g.FillRectangle(b, r);
                }
            }

            int indent = S(10) + (_sort == PropertyGridSort.Categorized ? S(10) : 0) + en.Level * S(14);
            if (en.IsExpandable)
            {
                Painter.Chevron(
                    g,
                    t.TextMuted,
                    new RectangleF(indent - S(12), r.Top, S(12f), r.Height),
                    S(6f),
                    en.IsExpanded ? ArrowDirection.Down : ArrowDirection.Right,
                    S(1.3f));
            }

            TextRenderer.DrawText(g, en.Label, Font, Rectangle.FromLTRB(
                indent + S(4),
                r.Top,
                nameW - S(4),
                r.Bottom), en.IsReadOnly ? t.TextMuted : t.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            g.DrawLine(line, nameW, r.Top, nameW, r.Bottom);
            if (en != _editEntry)
            {
                PaintValue(g, t, en, i, bold);
            }

            g.DrawLine(line, r.Left, r.Bottom - 1, r.Right, r.Bottom - 1);
        }

        g.Restore(state);
        if (_rows.Count == 0)
        {
            TextRenderer.DrawText(
                g,
                _objects.Length == 0
                    ? (DesignMode ? "XPropertyGrid: set SelectedObject at run time" : "Nothing selected")
                    : "No matching properties",
                Font,
                list,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        if (_showDescription)
        {
            PaintDescription(g, t, bold);
        }
    }

    private void PaintToolbar(Graphics g, XTheme t)
    {
        for (int i = 0; i < 2; i++)
        {
            var r = SortButton(i);
            bool on = (i == 0) == (_sort == PropertyGridSort.Categorized) && _sort != PropertyGridSort.NoSort;
            bool hot = r.Contains(PointToClient(MousePosition));
            if (on)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 60), r, S(4f), CornerShape);
            }
            else if (hot)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 18), r, S(4f), CornerShape);
            }

            var c = on ? t.Text : t.TextMuted;
            if (i == 0)
            {
                // categorized: grouped list
                using var b = new SolidBrush(c);
                float x = r.Left + S(7f);
                float y = r.Top + S(8f);
                g.FillRectangle(b, x, y, S(14f), S(2f));
                g.FillRectangle(b, x + S(4f), y + S(5f), S(10f), S(1.5f));
                g.FillRectangle(b, x, y + S(9f), S(14f), S(2f));
                g.FillRectangle(b, x + S(4f), y + S(14f), S(10f), S(1.5f));
            }
            else
            {
                using var f = new Font(Font.FontFamily, Font.Size * 0.78f, FontStyle.Bold);
                TextRenderer.DrawText(
                    g,
                    "A",
                    f,
                    new Rectangle(r.Left, r.Top + S(1), r.Width - S(8), r.Height / 2),
                    c,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Bottom | TextFormatFlags.NoPadding);
                TextRenderer.DrawText(
                    g,
                    "Z",
                    f,
                    new Rectangle(r.Left, r.Top + r.Height / 2 - S(1), r.Width - S(8), r.Height / 2),
                    c,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.NoPadding);
                using var p = new Pen(c, S(1.3f))
                {
                    EndCap = System.Drawing.Drawing2D.LineCap.Round,
                    StartCap = System.Drawing.Drawing2D.LineCap.Round
                };
                float ax = r.Right - S(8f);
                g.DrawLine(p, ax, r.Top + S(7f), ax, r.Bottom - S(7f));
                g.DrawLine(p, ax - S(3f), r.Bottom - S(10f), ax, r.Bottom - S(7f));
                g.DrawLine(p, ax + S(3f), r.Bottom - S(10f), ax, r.Bottom - S(7f));
            }
        }
    }

    private void PaintValue(Graphics g, XTheme t, PropertyGridEntry en, int i, Font bold)
    {
        var v = ValueRect(i);
        bool sel = i == _selected;
        var kind = ButtonFor(en);
        int right = v.Right - (kind != ButtonKind.None && (sel || i == _hot) ? S(28) : S(6));
        int x = v.Left + S(8);
        var color = en.IsReadOnly ? t.TextMuted : t.Text;
        var font = en.IsModified ? bold : Font;
        object? value = en.HasCommonValue ? en.Value : null;
        if (IsBool(en))
        {
            var box = new Rectangle(x, v.Top + (v.Height - S(16)) / 2, S(16), S(16));
            bool? b = en.HasCommonValue ? value as bool? : null;
            PaintCheck(g, t, box, b, !en.IsReadOnly);
            x += S(24);
            TextRenderer.DrawText(
                g,
                en.ValueText,
                font,
                Rectangle.FromLTRB(x, v.Top, right, v.Bottom),
                t.TextMuted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            return;
        }

        if (value is Color c)
        {
            ColorPickerPanel.PaintSwatch(g, new Rectangle(x, v.Top + (v.Height - S(16)) / 2, S(22), S(16)), c, S(3f), t, CornerShape);
            x += S(30);
        }
        else if (value is Image img)
        {
            var thumb = new Rectangle(x, v.Top + S(4), v.Height - S(8), v.Height - S(8));
            g.DrawImage(img, thumb);
            x += thumb.Width + S(8);
            TextRenderer.DrawText(
                g,
                $"{img.Width} × {img.Height}",
                font,
                Rectangle.FromLTRB(x, v.Top, right, v.Bottom),
                color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            PaintButton(g, t, en, i, kind);
            return;
        }
        else if (value is Font fv)
        {
            TextRenderer.DrawText(
                g,
                "Aa",
                fv.Size > 14 ? new Font(fv.FontFamily, 11f, fv.Style) : fv,
                new Rectangle(x, v.Top, S(24), v.Height),
                color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.NoPadding);
            x += S(28);
        }

        var text = en.ValueText;
        if (en.HasCommonValue && text.Length == 0 && value == null && en.PropertyType != typeof(string))
        {
            text = "(none)";
        }

        TextRenderer.DrawText(
            g,
            text,
            font,
            Rectangle.FromLTRB(x, v.Top, right, v.Bottom),
            color,
            TextFormatFlags.VerticalCenter
                | TextFormatFlags.Left
                | TextFormatFlags.EndEllipsis
                | TextFormatFlags.NoPrefix
                | TextFormatFlags.SingleLine);
        PaintButton(g, t, en, i, kind);
    }

    private void PaintButton(Graphics g, XTheme t, PropertyGridEntry en, int i, ButtonKind kind)
    {
        if (kind == ButtonKind.None || (i != _selected && i != _hot))
        {
            return;
        }

        var b = ButtonRect(i);
        if (b.Contains(PointToClient(MousePosition)))
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 22), b, S(3f), CornerShape);
        }

        if (kind == ButtonKind.List)
        {
            Painter.Chevron(g, t.TextMuted, b, S(7f), _dropDownOpen && i == _selected ? ArrowDirection.Up : ArrowDirection.Down, S(1.4f));
        }
        else
        {
            TextRenderer.DrawText(g, "…", Font, b, t.TextMuted, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void PaintCheck(Graphics g, XTheme t, Rectangle r, bool? state, bool enabled)
    {
        if (state == true)
        {
            Painter.FillShape(g, enabled ? t.Accent : t.TextDisabled, r, S(3f), CornerShape);
            using var pen = new Pen(t.AccentText, S(1.7f))
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round
            };
            g.DrawLines(
                pen,
                [
                    new PointF(r.Left + r.Width * 0.24f, r.Top + r.Height * 0.52f),
                    new PointF(r.Left + r.Width * 0.43f, r.Top + r.Height * 0.7f),
                    new PointF(r.Left + r.Width * 0.76f, r.Top + r.Height * 0.32f)]);
        }
        else
        {
            Painter.FillShape(g, t.InputBack, r, S(3f), CornerShape);
            Painter.DrawShape(g, t.InputBorder, 1f, new RectangleF(r.X + 0.5f, r.Y + 0.5f, r.Width - 1, r.Height - 1), S(3f), CornerShape);
            if (state == null)
            {
                using (var b = new SolidBrush(t.TextMuted))
                {
                    g.FillRectangle(b, r.Left + S(4), r.Top + r.Height / 2 - S(1), r.Width - S(8), S(2));
                }
            }
        }
    }

    private void PaintDescription(Graphics g, XTheme t, Font bold)
    {
        var r = new Rectangle(0, Height - DescH, Width, DescH);
        using (var b = new SolidBrush(ColorUtil.Blend(t.IsDark ? t.Window : t.Surface, t.Text, t.IsDark ? 0.05f : 0.03f)))
        {
            g.FillRectangle(b, r);
        }

        using (var p = new Pen(ColorUtil.WithAlpha(t.Text, 40)))
        {
            g.DrawLine(p, 0, r.Top, Width, r.Top);
        }

        var inner = Rectangle.Inflate(r, -S(10), -S(8));
        if (_error.Length > 0)
        {
            TextRenderer.DrawText(
                g,
                "Invalid value",
                bold,
                new Rectangle(inner.Left, inner.Top, inner.Width, Font.Height + S(2)),
                t.Danger,
                TextFormatFlags.Left);
            TextRenderer.DrawText(
                g,
                _error,
                Font,
                Rectangle.FromLTRB(inner.Left, inner.Top + Font.Height + S(4), inner.Right, inner.Bottom),
                t.Text,
                TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis);
            return;
        }

        var (entry, cat) = _selected >= 0 && _selected < _rows.Count ? _rows[_selected] : (null, null);
        string title = entry?.Label ?? cat ?? "";
        string body = entry?.Description ?? "";
        if (entry != null && entry.PropertyType != typeof(string))
        {
            title += $"  ·  {FriendlyType(entry.PropertyType)}";
        }

        TextRenderer.DrawText(
            g,
            title,
            bold,
            new Rectangle(inner.Left, inner.Top, inner.Width, Font.Height + S(2)),
            t.Text,
            TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        TextRenderer.DrawText(
            g,
            body,
            Font,
            Rectangle.FromLTRB(inner.Left, inner.Top + Font.Height + S(4), inner.Right, inner.Bottom),
            t.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    private static string FriendlyType(Type t)
    {
        var u = Nullable.GetUnderlyingType(t);
        if (u != null)
        {
            return FriendlyType(u) + "?";
        }

        return t == typeof(int)
            ? "int"
            : t == typeof(bool)
                ? "bool"
                : t == typeof(double)
                    ? "double"
                    : t == typeof(float) ? "float" : t == typeof(decimal) ? "decimal" : t == typeof(long) ? "long" : t.Name;
    }

    #endregion

    #region Mouse

    private int RowAt(Point p)
    {
        if (!ListRect.Contains(p))
        {
            return -1;
        }

        int i = _top + (p.Y - ListRect.Top) / RowH;
        return i < _rows.Count ? i : -1;
    }

    private bool NearSplitter(Point p) => ListRect.Contains(p) && Math.Abs(p.X - NameW) <= S(3);
    private bool NearDescription(Point p) => _showDescription && Math.Abs(p.Y - (Height - DescH)) <= S(3);

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        switch (_drag)
        {
            case Drag.Splitter:
                NameColumnRatio = e.X / (float)Math.Max(1, ListRect.Width);
                return;
            case Drag.Description:
                DescriptionHeight = (int)Math.Round((Height - e.Y) * 96f / DeviceDpi);
                return;
        }

        Cursor = NearSplitter(e.Location) ? Cursors.VSplit : NearDescription(e.Location) ? Cursors.HSplit : Cursors.Default;
        int hot = RowAt(e.Location);
        if (hot != _hot)
        {
            _hot = hot;
            Invalidate();
        }
        else if (_showToolbar && e.Y < ToolbarH)
        {
            Invalidate(new Rectangle(0, 0, S(80), ToolbarH));
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            if (NearSplitter(e.Location))
            {
                CommitEdit();
                _drag = Drag.Splitter;
                Capture = true;
                return;
            }

            if (NearDescription(e.Location))
            {
                _drag = Drag.Description;
                Capture = true;
                return;
            }
        }

        if (_showToolbar && e.Y < ToolbarH)
        {
            if (SortButton(0).Contains(e.Location))
            {
                PropertySort = PropertyGridSort.Categorized;
            }
            else if (SortButton(1).Contains(e.Location))
            {
                PropertySort = PropertyGridSort.Alphabetical;
            }

            return;
        }

        int i = RowAt(e.Location);
        if (i < 0)
        {
            Focus();
            return;
        }

        bool wasSelected = i == _selected;
        CommitEdit();
        Focus();
        SelectRow(i);
        var (entry, cat) = _rows[i];
        if (e.Button == MouseButtons.Right)
        {
            ShowContextMenu(e.Location);
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (cat != null)
        {
            ToggleCategory(cat);
            return;
        }

        var en = entry!;
        int indent = S(10) + (_sort == PropertyGridSort.Categorized ? S(10) : 0) + en.Level * S(14);
        if (e.X < NameW)
        {
            if (en.IsExpandable && (e.X < indent + S(2) || e.Clicks >= 2))
            {
                ToggleExpand(en);
            }
            else if (e.Clicks >= 2)
            {
                CycleValue(en);
            }

            return;
        }

        if (en.IsReadOnly)
        {
            return;
        }

        if (IsBool(en))
        {
            ToggleBool(en);
            return;
        }

        var kind = ButtonFor(en);
        if (kind != ButtonKind.None && ButtonRect(i).Contains(e.Location))
        {
            OpenEditor(en);
            return;
        }

        if (e.Clicks >= 2 && kind == ButtonKind.List && en.StandardValues is { Count: > 0 })
        {
            CycleValue(en);
            return;
        }

        if (en.CanEditAsText && !(kind == ButtonKind.List && en.StandardValuesExclusive && en.StandardValues is { Count: > 0 }))
        {
            BeginEdit(en, selectAll: !wasSelected);
        }
        else if (kind != ButtonKind.None)
        {
            OpenEditor(en);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_drag != Drag.None)
        {
            _drag = Drag.None;
            Capture = false;
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _top = Math.Clamp(_top - Math.Sign(e.Delta) * SystemInformation.MouseWheelScrollLines, 0, Math.Max(0, _rows.Count - Capacity));
        _vbar.Value = _top;
        PositionEditor();
        Invalidate();
    }

    private void ShowContextMenu(Point p)
    {
        var en = SelectedEntry;
        var menu = new XContextMenuStrip();
        if (en != null)
        {
            menu.Items.Add(new ToolStripMenuItem("Reset", null, (_, _) =>
            {
                try
                {
                    en.ResetValue();
                }
                catch (Exception ex) when (ex is not OutOfMemoryException)
                {
                    ShowError(ex);
                }
            })
            {
                Enabled = en.CanReset
            });
            menu.Items.Add(new ToolStripMenuItem("Copy value", null, (_, _) =>
            {
                if (en.ValueText.Length > 0)
                {
                    Clipboard.SetText(en.ValueText);
                }
            })
            {
                Enabled = en.ValueText.Length > 0
            });
            menu.Items.Add(new ToolStripSeparator());
        }

        menu.Items.Add(new ToolStripMenuItem(
            "Description",
            null,
            (_, _) => ShowDescription = !_showDescription)
        { Checked = _showDescription });
        menu.Items.Add(new ToolStripMenuItem("Expand all", null, (_, _) => ExpandAll()));
        menu.Items.Add(new ToolStripMenuItem("Collapse all", null, (_, _) => CollapseAll()));
        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    #endregion

    #region Selection & keyboard

    private int FirstEntryRow() => Math.Max(0, _rows.FindIndex(r => r.Entry != null));

    private void SelectRow(int i)
    {
        if (i < 0 || i >= _rows.Count)
        {
            return;
        }

        bool changed = i != _selected;
        _selected = i;
        if (i < _top)
        {
            _top = i;
        }
        else if (i >= _top + Capacity)
        {
            _top = i - Capacity + 1;
        }

        UpdateScroll();
        if (changed)
        {
            _error = "";
            SelectedEntryChanged?.Invoke(this, EventArgs.Empty);
        }

        Invalidate();
    }

    private void ToggleCategory(string cat)
    {
        if (!_collapsed.Remove(cat))
        {
            _collapsed.Add(cat);
        }

        RebuildRows();
    }

    private void ToggleExpand(PropertyGridEntry en)
    {
        if (!en.IsExpandable)
        {
            return;
        }

        en.IsExpanded = !en.IsExpanded;
        RebuildRows();
    }

    private void ToggleBool(PropertyGridEntry en)
    {
        if (en.IsReadOnly)
        {
            return;
        }

        bool cur = en.HasCommonValue && en.Value is true;
        Apply(en, () => en.SetValue(!cur));
    }

    /// <summary>
    /// Double-click a list property: step to the next standard value (like Visual Studio).
    /// </summary>
    private void CycleValue(PropertyGridEntry en)
    {
        if (en.IsReadOnly || en.IsFlagsEnum)
        {
            return;
        }

        if (IsBool(en))
        {
            ToggleBool(en);
            return;
        }

        var values = en.StandardValues;
        if (values is not { Count: > 1 })
        {
            return;
        }

        int i = values.ToList().FindIndex(v => Equals(v, en.Value));
        Apply(en, () => en.SetValue(values[(i + 1) % values.Count]));
    }

    private void Apply(PropertyGridEntry en, Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            ShowError(ex);
        }
    }

    private void ShowError(Exception ex)
    {
        _error = (ex is System.Reflection.TargetInvocationException { InnerException: { } inner } ? inner : ex).Message;
        Invalidate();
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up
            or Keys.Down
            or Keys.Left
            or Keys.Right
            or Keys.Home
            or Keys.End
            or Keys.PageUp
            or Keys.PageDown
            or Keys.Enter
            || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_rows.Count == 0)
        {
            return;
        }

        var (entry, cat) = _selected >= 0 && _selected < _rows.Count ? _rows[_selected] : (null, null);
        switch (e.KeyCode)
        {
            case Keys.Up:
                SelectRow(Math.Max(0, _selected - 1));
                break;
            case Keys.Down:
                SelectRow(Math.Min(_rows.Count - 1, _selected + 1));
                break;
            case Keys.PageUp:
                SelectRow(Math.Max(0, _selected - Capacity));
                break;
            case Keys.PageDown:
                SelectRow(Math.Min(_rows.Count - 1, _selected + Capacity));
                break;
            case Keys.Home:
                SelectRow(0);
                break;
            case Keys.End:
                SelectRow(_rows.Count - 1);
                break;
            case Keys.Left:
                if (cat != null && !_collapsed.Contains(cat))
                {
                    ToggleCategory(cat);
                }
                else if (entry is { IsExpanded: true })
                {
                    ToggleExpand(entry);
                }
                else if (entry?.Parent is { } p)
                {
                    SelectedEntry = p;
                }

                break;
            case Keys.Right:
                if (cat != null && _collapsed.Contains(cat))
                {
                    ToggleCategory(cat);
                }
                else if (entry is { IsExpandable: true, IsExpanded: false })
                {
                    ToggleExpand(entry);
                }

                break;
            case Keys.Space when entry != null && IsBool(entry):
                ToggleBool(entry);
                break;
            case Keys.F4 when entry != null && ButtonFor(entry) != ButtonKind.None:
                OpenEditor(entry);
                break;
            case Keys.Enter or Keys.F2 when entry != null:
                if (IsBool(entry))
                {
                    ToggleBool(entry);
                }
                else if (entry.CanEditAsText)
                {
                    BeginEdit(entry, selectAll: true);
                }
                else if (ButtonFor(entry) != ButtonKind.None)
                {
                    OpenEditor(entry);
                }

                break;
            case Keys.Enter when cat != null:
                ToggleCategory(cat);
                break;
            case Keys.Delete when entry is { CanReset: true } && e.Control:
                Apply(entry, entry.ResetValue);
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        // typing starts editing the selected value, like a spreadsheet
        if (char.IsControl(e.KeyChar) || SelectedEntry is not { } en || !en.CanEditAsText || IsBool(en))
        {
            return;
        }

        BeginEdit(en, selectAll: true);
        if (_editor != null)
        {
            _editor.Text = e.KeyChar.ToString();
            _editor.SelectionStart = 1;
        }

        e.Handled = true;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    #endregion

    #region Text editor

    public void BeginEdit(PropertyGridEntry en, bool selectAll = true)
    {
        int i = _rows.FindIndex(r => r.Entry == en);
        if (i < 0 || !en.CanEditAsText)
        {
            return;
        }

        CommitEdit();
        SelectRow(i);
        _editEntry = en;
        _editor = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = en.IsModified ? new Font(Font, FontStyle.Bold) : Font,
            BackColor = Theme.IsDark ? Theme.Window : Theme.Surface,
            ForeColor = Theme.Text,
            Text = en.HasCommonValue ? EditText(en) : "",
        };
        _editor.KeyDown += (_, e) =>
        {
            switch (e.KeyCode)
            {
                case Keys.Enter:
                    CommitEdit();
                    Focus();
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Escape:
                    CancelEdit();
                    Focus();
                    e.SuppressKeyPress = true;
                    break;
                case Keys.Up or Keys.Down:
                    int row = _selected;
                    if (CommitEdit())
                    {
                        Focus();
                        SelectRow(Math.Clamp(row + (e.KeyCode == Keys.Up ? -1 : 1), 0, _rows.Count - 1));
                    }

                    e.SuppressKeyPress = true;
                    break;
                case Keys.F4 or Keys.Down when e.Alt:
                    if (_editEntry is { } ee && ButtonFor(ee) != ButtonKind.None)
                    {
                        var target = ee;
                        CommitEdit();
                        OpenEditor(target);
                    }

                    e.SuppressKeyPress = true;
                    break;
            }
        };
        _editor.LostFocus += (_, _) => BeginInvoke(() =>
        {
            if (_editor != null && !_editor.Focused && !_dropDownOpen)
            {
                CommitEdit();
            }
        });
        Controls.Add(_editor);
        PositionEditor();
        _editor.Focus();
        if (selectAll)
        {
            _editor.SelectAll();
        }
        else
        {
            _editor.SelectionStart = _editor.TextLength;
        }

        Invalidate();
    }

    private static string EditText(PropertyGridEntry en)
    {
        var v = en.Value;
        if (v is string s)
        {
            return s;
        }

        try
        {
            return en.Converter.ConvertToString(en.Context, CultureInfo.CurrentCulture, v) ?? "";
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            return v?.ToString() ?? "";
        }
    }

    private void PositionEditor()
    {
        if (_editor == null || _editEntry == null)
        {
            return;
        }

        int i = _rows.FindIndex(r => r.Entry == _editEntry);
        if (i < _top || i >= _top + Capacity)
        {
            _editor.Visible = false;
            return;
        }

        var v = ValueRect(i);
        int right = v.Right - (ButtonFor(_editEntry) != ButtonKind.None ? S(28) : S(6));
        _editor.Visible = true;
        _editor.SetBounds(
            v.Left + S(8),
            v.Top + (v.Height - _editor.PreferredHeight) / 2,
            Math.Max(S(20), right - v.Left - S(8)),
            _editor.PreferredHeight);
    }

    /// <summary>
    /// Commits the inline editor. Returns false (and keeps it open) when the text doesn't convert.
    /// </summary>
    private bool CommitEdit()
    {
        if (_editor == null || _editEntry == null)
        {
            return true;
        }

        var en = _editEntry;
        var text = _editor.Text;
        bool changed = !en.HasCommonValue || text != EditText(en);
        if (changed)
        {
            try
            {
                en.SetValueFromText(text);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                ShowError(ex);
                _editor.SelectAll();
                return false;
            }
        }

        CloseEditor();
        return true;
    }

    private void CancelEdit()
    {
        _error = "";
        CloseEditor();
    }

    private void CloseEditor()
    {
        var ed = _editor;
        _editor = null;
        _editEntry = null;
        if (ed != null)
        {
            Controls.Remove(ed);
            ed.Dispose();
        }

        Invalidate();
    }

    #endregion

    #region Drop-downs and dialogs

    /// <summary>
    /// Opens the value's editor: color picker, flags list, standard values list, or the property's UITypeEditor.
    /// </summary>
    public void OpenEditor(PropertyGridEntry en)
    {
        if (en.IsReadOnly)
        {
            return;
        }

        CommitEdit();
        int i = _rows.FindIndex(r => r.Entry == en);
        if (i < 0)
        {
            return;
        }

        SelectRow(i);
        if (en.PropertyType == typeof(Color))
        {
            var panel = new ColorPickerPanel(en.HasCommonValue && en.Value is Color c ? c : Color.Empty, true, true);
            panel.Picked += (_, e) =>
            {
                Apply(en, () => en.SetValue(e.Color));
                if (e.Close)
                {
                    CloseEditorDropDown();
                }
            };
            ShowPopup(i, panel, disposeContent: true);
            return;
        }

        if (en.IsFlagsEnum)
        {
            ShowFlags(i, en);
            return;
        }

        if (en.Editor is { } ed && ed.GetEditStyle(en.Context) is UITypeEditorEditStyle.DropDown or UITypeEditorEditStyle.Modal)
        {
            Apply(en, () =>
            {
                var ctx = en.Context;
                var old = en.Value;
                var nv = ed.EditValue(ctx, ctx, old);
                if (!Equals(nv, old) || (nv != null && !nv.GetType().IsValueType && nv is not string))
                {
                    en.SetValue(nv);
                }
            });
            Invalidate();
            return;
        }

        if (en.StandardValues is { Count: > 0 } values)
        {
            ShowList(i, en, values);
        }
    }

    private void ShowList(int row, PropertyGridEntry en, IReadOnlyList<object?> values)
    {
        var list = new XItemList { RowHeight = 28 };
        string Text(object? v)
        {
            try
            {
                return en.Converter.ConvertToString(en.Context, CultureInfo.CurrentCulture, v) ?? "";
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return v?.ToString() ?? "";
            }
        }

        list.Items = values.Select(v => new XItemList.Item(Text(v), Tag: v)).ToList();
        int current = values.ToList().FindIndex(v => Equals(v, en.Value));
        list.SelectedIndex = current;
        list.Size = new Size(Math.Max(ValueRect(row).Width, S(160)), Math.Min(S(28) * values.Count + S(4), S(28) * 10 + S(4)));
        list.EnsureVisible(current);
        list.ItemClick += (_, _) =>
        {
            if (list.SelectedItem is { } it)
            {
                Apply(en, () => en.SetValue(it.Tag));
            }

            CloseEditorDropDown();
        };
        list.KeyDown += (_, e) =>
        {
            if (e.KeyCode is Keys.Down or Keys.Up)
            {
                list.MoveSelection(e.KeyCode == Keys.Down ? 1 : -1);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Enter)
            {
                if (list.SelectedItem is { } it)
                {
                    Apply(en, () => en.SetValue(it.Tag));
                }

                CloseEditorDropDown();
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                CloseEditorDropDown();
                e.Handled = true;
            }
        };
        ShowPopup(row, list, disposeContent: true, focus: list);
    }

    private void ShowFlags(int row, PropertyGridEntry en)
    {
        var type = en.PropertyType;
        var under = Enum.GetUnderlyingType(type);
        long current = en.HasCommonValue && en.Value != null ? Convert.ToInt64(en.Value, CultureInfo.InvariantCulture) : 0;
        var panel = new XPanel
        {
            CornerRadius = 0,
            Padding = new Padding(S(8)),
            FillColor = Theme.MenuBack,
            BorderColor = Theme.MenuBorder
        };
        int y = S(8);
        var boxes = new List<(XCheckBox Box, long Bit)>();
        foreach (var name in Enum.GetNames(type))
        {
            long bit = Convert.ToInt64(Enum.Parse(type, name), CultureInfo.InvariantCulture);
            if (bit == 0)
            {
                continue;
            }

            var box = new XCheckBox
            {
                Text = name,
                AutoSize = true,
                Location = new Point(S(10), y),
                Checked = (current & bit) == bit
            };
            boxes.Add((box, bit));
            panel.Controls.Add(box);
            y += S(28);
        }

        panel.Size = new Size(Math.Max(ValueRect(row).Width, S(180)), y + S(8));
        bool syncing = false;
        foreach (var (box, bit) in boxes)
        {
            box.CheckedChanged += (_, _) =>
            {
                if (syncing)
                {
                    return;
                }

                long v = box.Checked ? current | bit : current & ~bit;
                current = v;
                Apply(en, () => en.SetValue(Enum.ToObject(type, Convert.ChangeType(v, under, CultureInfo.InvariantCulture))));
                syncing = true;
                foreach (var (b2, bit2) in boxes)
                {
                    b2.Checked = (current & bit2) == bit2; // composite flags follow
                }

                syncing = false;
            };
        }

        ShowPopup(row, panel, disposeContent: true);
    }

    private void ShowPopup(int row, Control content, bool disposeContent, Control? focus = null)
    {
        CloseEditorDropDown();
        var v = ValueRect(row);
        if (content.Width < v.Width)
        {
            content.Width = v.Width;
        }

        _popup = new XEditBase.PopupHost(content);
        var popup = _popup;
        _dropDownOpen = true;
        popup.Closed += (_, _) =>
        {
            _dropDownOpen = false;
            if (_popup == popup)
            {
                _popup = null;
            }

            BeginInvoke(() =>
            {
                if (!disposeContent)
                {
                    popup.Items.Clear();
                }

                popup.Dispose();
                Focus();
                Invalidate();
            });
        };
        var screen = Screen.FromControl(this).WorkingArea;
        var below = PointToScreen(new Point(v.Left, v.Bottom));
        var loc = below.Y + content.Height > screen.Bottom ? new Point(v.Left, v.Top - content.Height) : new Point(v.Left, v.Bottom);
        popup.Show(this, loc);
        (focus ?? content).Focus();
        Invalidate();
    }

    /// <summary>
    /// IWindowsFormsEditorService.DropDownControl: shows the editor's control and waits until it closes.
    /// </summary>
    internal void ShowEditorDropDown(PropertyGridEntry en, Control control)
    {
        int row = _rows.FindIndex(r => r.Entry == en);
        if (row < 0)
        {
            row = Math.Max(0, _selected);
        }

        ShowPopup(row, control, disposeContent: false);
        var popup = _popup;
        while (_dropDownOpen && popup is { IsDisposed: false, Visible: true })
        {
            Application.DoEvents();
            if (_dropDownOpen)
            {
                Native.WaitMessage();
            }
        }
    }

    internal void CloseEditorDropDown() => _popup?.Close(ToolStripDropDownCloseReason.CloseCalled);

    #endregion

    protected override void OnThemeChanged()
    {
        base.OnThemeChanged();
        if (_editor != null)
        {
            _editor.BackColor = Theme.IsDark ? Theme.Window : Theme.Surface;
            _editor.ForeColor = Theme.Text;
        }

        Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _popup?.Dispose();
            _editor?.Dispose();
        }

        base.Dispose(disposing);
    }
}
