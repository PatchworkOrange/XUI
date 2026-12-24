using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// Explorer-style breadcrumb: clickable path segments, chevrons that drop down the children of each level
/// (ChildrenRequested), leading segments collapse into "…" when space runs out, click empty space (or
/// Ctrl+L / F4) to type a path, and back / forward history.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(PathChanged)), DefaultProperty(nameof(Path))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Path), nameof(PathSeparator), nameof(RootGlyph), nameof(ShowNavigationButtons), nameof(AllowEdit))]
[Description("Breadcrumb path bar with child drop-downs, overflow, editing and history.")]
public class XBreadcrumb : XControl
{
    private string _path = "";
    private string _separator = "\\";
    private string _rootGlyph = "E80F";
    private bool _navButtons = true;
    private bool _allowEdit = true;
    private readonly Stack<string> _back = new();
    private readonly Stack<string> _forward = new();
    private readonly List<(string Kind, int Index, Rectangle Bounds)> _parts = [];
    private (string Kind, int Index)? _hot;
    private TextBox? _editor;
    private int _radius = 4;

    public XBreadcrumb()
    {
        SetStyle(ControlStyles.Selectable, true);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(420, 34);

    public event EventHandler? PathChanged;
    public event EventHandler<BreadcrumbPathEventArgs>? PathChanging;
    public event EventHandler<BreadcrumbChildrenEventArgs>? ChildrenRequested;

    #region Properties

    [Category("Behavior"), DefaultValue(""), Bindable(true)]
    public string Path
    {
        get => _path;
        set => Navigate(value, addHistory: false);
    }

    [Category("Behavior"), DefaultValue("\\")]
    public string PathSeparator
    {
        get => _separator;
        set
        {
            _separator = string.IsNullOrEmpty(value) ? "\\" : value;
            Invalidate();
        }
    }

    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    [Category("Appearance"), DefaultValue("E80F"), Description("Glyph shown before the first segment (empty = none).")]
    public string RootGlyph
    {
        get => _rootGlyph;
        set
        {
            _rootGlyph = value ?? "";
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool ShowNavigationButtons
    {
        get => _navButtons;
        set
        {
            _navButtons = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Click empty space to type a path.")]
    public bool AllowEdit
    {
        get => _allowEdit;
        set => _allowEdit = value;
    }

    [Category("Appearance"), DefaultValue(4)]
    public override int CornerRadius
    {
        get => _radius;
        set
        {
            _radius = Math.Max(0, value);
            Invalidate();
        }
    }

    [Browsable(false)]
    public bool CanGoBack => _back.Count > 0;

    [Browsable(false)]
    public bool CanGoForward => _forward.Count > 0;

    [Browsable(false)]
    public string[] Segments => _path.Split(_separator, StringSplitOptions.RemoveEmptyEntries);

    #endregion

    #region Navigation

    /// <summary>
    /// Goes to a path (raises PathChanging, which may redirect or cancel).
    /// </summary>
    public bool Navigate(string? path, bool addHistory = true)
    {
        path = (path ?? "").Trim();
        while (path.EndsWith(_separator, StringComparison.Ordinal) && path.Length > _separator.Length)
        {
            path = path[..^_separator.Length];
        }

        if (path == _path)
        {
            return true;
        }

        var e = new BreadcrumbPathEventArgs(path);
        PathChanging?.Invoke(this, e);
        if (e.Cancel)
        {
            return false;
        }

        if (addHistory)
        {
            _back.Push(_path);
            _forward.Clear();
        }

        _path = e.Path;
        Invalidate();
        PathChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    public void GoBack()
    {
        if (_back.Count == 0)
        {
            return;
        }

        _forward.Push(_path);
        Navigate(_back.Pop(), addHistory: false);
    }

    public void GoForward()
    {
        if (_forward.Count == 0)
        {
            return;
        }

        _back.Push(_path);
        Navigate(_forward.Pop(), addHistory: false);
    }

    public void GoUp()
    {
        var s = Segments;
        if (s.Length > 1)
        {
            Navigate(string.Join(_separator, s[..^1]));
        }
    }

    private string PathUpTo(int index) => string.Join(_separator, Segments.Take(index + 1));

    #endregion

    #region Layout & paint

    private void DoLayout(Graphics g)
    {
        _parts.Clear();
        int h = Height;
        int x = S(4);
        int btn = S(30);
        if (_navButtons)
        {
            _parts.Add(("back", 0, new Rectangle(x, S(3), btn, h - S(6))));
            x += btn;
            _parts.Add(("forward", 0, new Rectangle(x, S(3), btn, h - S(6))));
            x += btn;
            _parts.Add(("up", 0, new Rectangle(x, S(3), btn, h - S(6))));
            x += btn + S(4);
        }

        if (_rootGlyph.Length > 0)
        {
            _parts.Add(("root", -1, new Rectangle(x, S(3), S(28), h - S(6))));
            x += S(28);
        }

        var segs = Segments;
        int chev = S(18);
        var widths = segs.Select(s => TextRenderer.MeasureText(g, s, Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(16)).ToArray();
        int available = Width - x - S(40);
        int first = 0;
        while (first < segs.Length - 1 && widths.Skip(first).Sum() + (segs.Length - first) * chev + (first > 0 ? S(28) : 0) > available)
        {
            first++;
        }

        if (first > 0)
        {
            _parts.Add(("overflow", first - 1, new Rectangle(x, S(3), S(26), h - S(6))));
            x += S(28);
        }

        if (_rootGlyph.Length > 0 || first > 0)
        {
            _parts.Add(("chevron", first - 1, new Rectangle(x, S(3), chev, h - S(6))));
            x += chev;
        }

        for (int i = first; i < segs.Length; i++)
        {
            int w = Math.Min(widths[i], Math.Max(S(40), Width - x - S(40)));
            _parts.Add(("segment", i, new Rectangle(x, S(3), w, h - S(6))));
            x += w;
            if (i < segs.Length - 1 || ChildrenRequested != null)
            {
                _parts.Add(("chevron", i, new Rectangle(x, S(3), chev, h - S(6))));
                x += chev;
            }
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var r = new RectangleF(0, 0, Width, Height);
        Painter.FillShape(g, t.InputBack, r, S((float)_radius), CornerShape);
        Painter.DrawShape(
            g,
            Focused || _editor != null ? t.BorderFocused : IsHovered ? t.BorderHover : t.InputBorder,
            S(1f),
            r,
            S((float)_radius),
            CornerShape);
        if (_editor != null)
        {
            return;
        }

        DoLayout(g);
        var segs = Segments;
        foreach (var (kind, index, b) in _parts)
        {
            bool hot = _hot is { } h && h.Kind == kind && h.Index == index;
            bool enabled = kind switch
            {
                "back" => CanGoBack,
                "forward" => CanGoForward,
                "up" => segs.Length > 1,
                _ => true
            };
            if (hot && enabled)
            {
                Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, 22), b, S(4f), CornerShape);
            }

            var fore = enabled ? t.Text : t.TextDisabled;
            switch (kind)
            {
                case "back":
                    GlyphPainter.Draw(g, "E72B", b, fore, S(13f));
                    break;
                case "forward":
                    GlyphPainter.Draw(g, "E72A", b, fore, S(13f));
                    break;
                case "up":
                    GlyphPainter.Draw(g, "E74A", b, fore, S(13f));
                    break;
                case "root":
                    GlyphPainter.Draw(g, _rootGlyph, b, t.TextMuted, S(15f));
                    break;
                case "overflow":
                    TextRenderer.DrawText(g, "…", Font, b, t.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    break;
                case "chevron":
                    Painter.Chevron(g, t.TextMuted, b, S(7f), ArrowDirection.Right, S(1.3f));
                    break;
                default:
                    bool last = index == segs.Length - 1;
                    using (var f = last ? new Font(Font, FontStyle.Bold) : (Font)Font.Clone())
                    {
                        TextRenderer.DrawText(
                            g,
                            segs[index],
                            f,
                            b,
                            t.Text,
                            TextFormatFlags.HorizontalCenter
                                | TextFormatFlags.VerticalCenter
                                | TextFormatFlags.EndEllipsis
                                | TextFormatFlags.NoPrefix);
                    }

                    break;
            }
        }
    }

    #endregion

    #region Input

    private (string Kind, int Index, Rectangle Bounds)? HitPart(Point p) =>
        _parts.Cast<(string, int, Rectangle)?>().FirstOrDefault(x => x!.Value.Item3.Contains(p));

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        var hit = HitPart(e.Location);
        var key = hit is { } h ? (h.Kind, h.Index) : ((string, int)?)null;
        Cursor = hit == null && _allowEdit ? Cursors.IBeam : Cursors.Default;
        if (key != _hot)
        {
            _hot = key;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = null;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        var hit = HitPart(e.Location);
        if (hit == null)
        {
            if (_allowEdit)
            {
                BeginEdit();
            }

            return;
        }

        var (kind, index, b) = hit.Value;
        switch (kind)
        {
            case "back":
                GoBack();
                break;
            case "forward":
                GoForward();
                break;
            case "up":
                GoUp();
                break;
            case "root":
                if (Segments.Length > 0)
                {
                    Navigate(Segments[0]);
                }

                break;
            case "segment":
                Navigate(PathUpTo(index));
                break;
            case "chevron":
                ShowChildren(index, b);
                break;
            case "overflow":
                ShowOverflow(index, b);
                break;
        }
    }

    private void ShowChildren(int index, Rectangle at)
    {
        string basePath = index < 0 ? "" : PathUpTo(index);
        var args = new BreadcrumbChildrenEventArgs(basePath);
        ChildrenRequested?.Invoke(this, args);
        if (args.Children.Count == 0)
        {
            return;
        }

        var menu = new XContextMenuStrip();
        string next = index + 1 < Segments.Length ? Segments[index + 1] : "";
        foreach (var c in args.Children)
        {
            var child = c;
            var mi = new ToolStripMenuItem(c) { Checked = c == next };
            mi.Click += (_, _) => Navigate(basePath.Length == 0 ? child : basePath + _separator + child);
            menu.Items.Add(mi);
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, new Point(at.Left, Height));
    }

    private void ShowOverflow(int lastHidden, Rectangle at)
    {
        var menu = new XContextMenuStrip();
        for (int i = lastHidden; i >= 0; i--)
        {
            int idx = i;
            menu.Items.Add(Segments[i], null, (_, _) => Navigate(PathUpTo(idx)));
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, new Point(at.Left, Height));
    }

    /// <summary>
    /// Switches to a text box for typing a path.
    /// </summary>
    public void BeginEdit()
    {
        if (_editor != null)
        {
            return;
        }

        _editor = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Text = _path,
            Font = Font,
            BackColor = Theme.InputBack,
            ForeColor = Theme.Text
        };
        int ih = _editor.PreferredHeight;
        _editor.SetBounds(S(10), (Height - ih) / 2, Width - S(20), ih);
        _editor.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                var text = _editor!.Text;
                EndEdit();
                Navigate(text);
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                EndEdit();
                e.SuppressKeyPress = true;
            }
        };
        _editor.LostFocus += (_, _) => BeginInvoke(EndEdit);
        Controls.Add(_editor);
        _editor.Focus();
        _editor.SelectAll();
        Invalidate();
    }

    private void EndEdit()
    {
        var ed = _editor;
        if (ed == null)
        {
            return;
        }

        _editor = null;
        Controls.Remove(ed);
        ed.Dispose();
        Invalidate();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (ContainsFocus && _editor == null)
        {
            switch (keyData)
            {
                case Keys.Control | Keys.L or Keys.F4 when _allowEdit:
                    BeginEdit();
                    return true;
                case Keys.Alt | Keys.Left:
                    GoBack();
                    return true;
                case Keys.Alt | Keys.Right:
                    GoForward();
                    return true;
                case Keys.Alt | Keys.Up:
                    GoUp();
                    return true;
            }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }

    #endregion
}
