using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Design;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Ribbon;

[ToolboxItem(true)]
[Designer(typeof(XBackstageViewDesigner))]
[DefaultEvent("SelectedTabChanged")]
[Description("Backstage view: full-window File page with navigation tabs and commands.")]
public class XBackstageView : XControl
{
    private XBackstageTab? _selected;

    private int _paneWidth = 220;

    private int _hot = -2;

    private Color _paneColor;

    private Color _paneFore;

    private string _backText = "Back";

    private bool _open;

    private readonly AnimatedValue _slide;

    private readonly List<(XBackstageTab? Tab, Rectangle Bounds)> _rows = new List<(XBackstageTab, Rectangle)>();

    private Control? _homeParent;

    private Rectangle _homeBounds;

    private AnchorStyles _homeAnchor;

    private Form? _host;

    private int _top;

    protected override Size DefaultSize => new Size(520, 320);

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public IReadOnlyList<XBackstageTab> Tabs => Controls.OfType<XBackstageTab>().Reverse().ToList();

    [Browsable(false)]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XBackstageTab? SelectedTab
    {
        get
        {
            return _selected;
        }
        set
        {
            if (value?.Parent == this && value.Kind == BackstageItemKind.Tab)
            {
                Select(value);
            }
        }
    }

    [Category("Behavior")]
    [DefaultValue(0)]
    [Description("Which tab is open (index among the Tab items).")]
    public int SelectedIndex
    {
        get
        {
            List<XBackstageTab> list = Tabs.Where((XBackstageTab t) => t.Kind == BackstageItemKind.Tab).ToList();
            return (_selected != null) ? Math.Max(0, list.IndexOf(_selected)) : 0;
        }
        set
        {
            List<XBackstageTab> list = Tabs.Where((XBackstageTab t) => t.Kind == BackstageItemKind.Tab).ToList();
            if (value >= 0 && value < list.Count)
            {
                SelectedTab = list[value];
            }
        }
    }

    [Category("Layout")]
    [DefaultValue(220)]
    public int PaneWidth
    {
        get
        {
            return _paneWidth;
        }
        set
        {
            _paneWidth = Math.Clamp(value, 120, 480);
            PerformLayout();
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DefaultValue("Back")]
    [Localizable(true)]
    public string BackText
    {
        get
        {
            return _backText;
        }
        set
        {
            _backText = value ?? "";
            Invalidate();
        }
    }

    [Category("Colors")]
    [Description("Navigation pane color. Empty = the ribbon's application button color.")]
    public Color PaneColor
    {
        get
        {
            return _paneColor;
        }
        set
        {
            _paneColor = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color PaneForeColor
    {
        get
        {
            return _paneFore;
        }
        set
        {
            _paneFore = value;
            Invalidate();
        }
    }

    [Browsable(false)]
    public bool IsOpen => _open;

    private float Slide => Math.Clamp(_slide.Value, 0f, 1f);

    private int PaneX => (int)((0f - (1f - Slide)) * (float)S(_paneWidth) * 0.35f);

    private int TitleH => S(78);

    public override Rectangle DisplayRectangle
    {
        get
        {
            int num = S(_paneWidth) + S(40) + (int)((1f - Slide) * (float)S(60));
            return new Rectangle(num, TitleH, Math.Max(0, Width - num - S(24)), Math.Max(0, Height - TitleH - S(16)));
        }
    }

    public event EventHandler? SelectedTabChanged;

    public event EventHandler? Opened;

    public event EventHandler? Closed;

    public XBackstageView()
    {
        SetStyle(ControlStyles.ContainerControl | ControlStyles.Selectable, value: true);
        _slide = CreateAnimation(1f);
        AnimationDuration = 0;
    }

    private bool ShouldSerializePaneColor()
    {
        return !_paneColor.IsEmpty;
    }

    private bool ShouldSerializePaneForeColor()
    {
        return !_paneFore.IsEmpty;
    }

    private void ResetPaneColor()
    {
        PaneColor = Color.Empty;
    }

    private void ResetPaneForeColor()
    {
        PaneForeColor = Color.Empty;
    }

    public XBackstageTab AddTab(string text, string glyph = "", BackstageItemKind kind = BackstageItemKind.Tab, bool footer = false)
    {
        XBackstageTab xBackstageTab = new XBackstageTab(text, kind)
        {
            Glyph = glyph,
            IsFooter = footer
        };
        Controls.Add(xBackstageTab);
        Controls.SetChildIndex(xBackstageTab, 0);
        return xBackstageTab;
    }

    public void Open(Form host, int top)
    {
        if (_open)
        {
            return;
        }

        _homeParent = Parent;
        _homeBounds = Bounds;
        _homeAnchor = Anchor;
        if (Parent != host)
        {
            Parent = host;
        }

        Anchor = AnchorStyles.Top | AnchorStyles.Left;
        _host = host;
        _top = top;
        host.Resize += HostResize;
        HostResize(host, EventArgs.Empty);
        _open = true;
        Visible = true;
        BringToFront();
        if (_selected == null || _selected.Kind != BackstageItemKind.Tab)
        {
            _selected = Tabs.FirstOrDefault((XBackstageTab t) => t.Kind == BackstageItemKind.Tab);
        }

        SyncTabs();
        _slide.Snap(0f);
        _slide.AnimateTo(1f, 260);
        Focus();
        Opened?.Invoke(this, EventArgs.Empty);
    }

    public void Close()
    {
        if (_open)
        {
            _open = false;
            Visible = false;
            if (_host != null)
            {
                _host.Resize -= HostResize;
                _host = null;
            }

            if (_homeParent != null && _homeParent != Parent)
            {
                Parent = _homeParent;
            }

            Anchor = _homeAnchor;
            Bounds = _homeBounds;
            Closed?.Invoke(this, EventArgs.Empty);
        }
    }

    private void HostResize(object? sender, EventArgs e)
    {
        if (_host != null)
        {
            Bounds = new Rectangle(0, _top, _host.ClientSize.Width, Math.Max(0, _host.ClientSize.Height - _top));
        }
    }

    protected override void OnCreateControl()
    {
        base.OnCreateControl();
        if (!DesignMode && !_open)
        {
            Visible = false;
        }
    }

    private void SyncTabs()
    {
        SuspendLayout();
        List<XBackstageTab> list = Tabs.ToList();
        foreach (XBackstageTab item in list)
        {
            if (item.Visible = item == _selected && item.Kind == BackstageItemKind.Tab)
            {
                item.Bounds = DisplayRectangle;
            }
        }

        for (int i = 0; i < list.Count; i++)
        {
            Controls.SetChildIndex(list[i], 0);
        }

        ResumeLayout(performLayout: false);
        Invalidate();
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_selected != null && _selected.Visible)
        {
            _selected.Bounds = DisplayRectangle;
        }
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        PerformLayout();
        Invalidate();
    }

    private void Select(XBackstageTab tab)
    {
        if (tab != _selected)
        {
            _selected = tab;
            SyncTabs();
            SelectedTabChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnControlAdded(ControlEventArgs e)
    {
        base.OnControlAdded(e);
        if (e.Control is XBackstageTab xBackstageTab)
        {
            if (_selected == null && xBackstageTab.Kind == BackstageItemKind.Tab)
            {
                _selected = xBackstageTab;
            }

            SyncTabs();
        }
    }

    protected override void OnControlRemoved(ControlEventArgs e)
    {
        base.OnControlRemoved(e);
        if (e.Control == _selected)
        {
            _selected = Tabs.FirstOrDefault((XBackstageTab t) => t.Kind == BackstageItemKind.Tab);
            SyncTabs();
        }
    }

    private void LayoutRows()
    {
        _rows.Clear();
        int paneX = PaneX;
        int width = S(_paneWidth);
        int rowH = S(44);
        IReadOnlyList<XBackstageTab> tabs = Tabs;
        int num = Enumerable.Count(tabs, (XBackstageTab t) => t.Kind == BackstageItemKind.Separator);
        int num2 = tabs.Count - num;
        if (num2 > 0)
        {
            int num3 = Height - S(70) - S(12) - S(8) - num * S(17);
            rowH = Math.Clamp(num3 / num2, S(30), S(44));
        }

        _rows.Add((null, new Rectangle(paneX + S(8), S(10), S(44), S(44))));
        int num4 = S(70);
        foreach (XBackstageTab item in Tabs.Where((XBackstageTab t) => !t.IsFooter))
        {
            int num5 = ((item.Kind == BackstageItemKind.Separator) ? S(17) : rowH);
            _rows.Add((item, new Rectangle(paneX, num4, width, num5)));
            num4 += num5;
        }

        List<XBackstageTab> list = Tabs.Where((XBackstageTab t) => t.IsFooter).ToList();
        int val = Height - S(12) - list.Sum((XBackstageTab t) => (t.Kind == BackstageItemKind.Separator) ? S(17) : rowH);
        val = Math.Max(val, num4 + S(8));
        foreach (XBackstageTab item2 in list)
        {
            int num6 = ((item2.Kind == BackstageItemKind.Separator) ? S(17) : rowH);
            _rows.Add((item2, new Rectangle(paneX, val, width, num6)));
            val += num6;
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        if (_slide.IsAnimating)
        {
            PerformLayout();
        }

        Graphics graphics = e.Graphics;
        XTheme theme = XControl.Theme;
        using (SolidBrush brush = new SolidBrush(theme.Window))
        {
            graphics.FillRectangle(brush, ClientRectangle);
        }

        Color color = _paneColor.Or(theme.RibbonAppButton);
        Color color2 = _paneFore.Or(theme.RibbonAppButtonText);
        int num = S(_paneWidth);
        LayoutRows();
        Painter.FillShape(
            graphics,
            color,
            theme.AccentGradientEnd.IsEmpty ? Color.Empty : ColorUtil.Blend(color, theme.AccentGradientEnd, 0.5f),
            90f,
            new RectangleF(PaneX, 0f, num, Height),
            0f,
            CornerShape);
        foreach (var item in from p in _rows.Select(((XBackstageTab Tab, Rectangle Bounds) x, int i) => (x: x, i: i))
                             select (Tab: p.x.Tab, Bounds: p.x.Bounds))
        {
            XBackstageTab tab = item.Tab;
            Rectangle r = item.Bounds;
            int num2 = _rows.FindIndex(((XBackstageTab? Tab, Rectangle Bounds) x) => x.Tab == tab && x.Bounds == r);
            bool flag = num2 == _hot;
            if (tab == null)
            {
                if (flag)
                {
                    Painter.FillShape(graphics, ColorUtil.WithAlpha(color2, 40), r, (float)r.Width / 2f, CornerShape);
                }

                using (Pen pen = new Pen(color2, S(1.5f)))
                {
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.DrawEllipse(pen, Rectangle.Inflate(r, -S(6), -S(6)));
                    GlyphPainter.Draw(graphics, "E72B", r, color2, S(13f));
                }

                continue;
            }

            if (tab.Kind == BackstageItemKind.Separator)
            {
                using (Pen pen2 = new Pen(ColorUtil.WithAlpha(color2, 70)))
                {
                    graphics.DrawLine(pen2, r.Left + S(20), r.Top + r.Height / 2, r.Right - S(20), r.Top + r.Height / 2);
                }

                continue;
            }

            bool flag2 = tab == _selected && tab.Kind == BackstageItemKind.Tab;
            if (flag2)
            {
                using SolidBrush brush2 = new SolidBrush(ColorUtil.WithAlpha(color2, 50));
                graphics.FillRectangle(brush2, r);
            }
            else if (flag)
            {
                using SolidBrush brush3 = new SolidBrush(ColorUtil.WithAlpha(color2, 26));
                graphics.FillRectangle(brush3, r);
            }

            int num3 = r.Left + S(24);
            if (tab.Glyph.Length > 0)
            {
                GlyphPainter.Draw(graphics, tab.Glyph, new Rectangle(num3, r.Top, S(20), r.Height), color2, S(15f));
                num3 += S(32);
            }

            TextRenderer.DrawText(
                graphics,
                tab.Text,
                flag2 ? new Font(Font, FontStyle.Bold) : Font,
                Rectangle.FromLTRB(num3, r.Top, r.Right - S(8), r.Bottom),
                color2,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.VerticalCenter);
        }

        if (_selected != null && _selected.Kind == BackstageItemKind.Tab)
        {
            Rectangle displayRectangle = DisplayRectangle;
            using Font font = new Font(Font.FontFamily, Font.Size * 2.2f, FontStyle.Regular);
            TextRenderer.DrawText(
                graphics,
                _selected.Text,
                font,
                new Rectangle(displayRectangle.Left, S(18), displayRectangle.Width, font.Height + S(8)),
                theme.Text,
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }

        if (DesignMode && Tabs.Count == 0)
        {
            TextRenderer.DrawText(
                graphics,
                "Use the smart tag to add backstage tabs",
                Font,
                DisplayRectangle,
                theme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    internal int RowAt(Point p)
    {
        return _rows.FindIndex(((XBackstageTab? Tab, Rectangle Bounds) r) =>
        {
            int result;
            if (r.Bounds.Contains(p))
            {
                XBackstageTab? item = r.Tab;
                result = ((item == null || item.Kind != BackstageItemKind.Separator) ? 1 : 0);
            }
            else
            {
                result = 0;
            }

            return (byte)result != 0;
        });
    }

    internal XBackstageTab? TabAt(Point p)
    {
        int num = RowAt(p);
        return (num >= 0) ? _rows[num].Tab : null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int num = RowAt(e.Location);
        if (num != _hot)
        {
            _hot = num;
            Cursor = ((num >= 0) ? Cursors.Hand : Cursors.Default);
            Invalidate(new Rectangle(0, 0, S(_paneWidth) + S(4), Height));
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -2;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        if (e.Button == MouseButtons.Left)
        {
            int num = RowAt(e.Location);
            if (num >= 0)
            {
                Activate(_rows[num].Tab);
            }
        }
    }

    private void Activate(XBackstageTab? tab)
    {
        if (tab == null)
        {
            Close();
        }
        else if (DesignMode)
        {
            if (tab.Kind == BackstageItemKind.Tab)
            {
                Select(tab);
            }
        }
        else if (tab.Kind == BackstageItemKind.Command)
        {
            Close();
            tab.RaiseClick();
        }
        else if (tab.Kind == BackstageItemKind.Tab)
        {
            Select(tab);
        }
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (!_open)
        {
            return base.ProcessCmdKey(ref msg, keyData);
        }

        List<XBackstageTab> list = Tabs.Where((XBackstageTab t) => t.Kind != BackstageItemKind.Separator).ToList();
        int num = ((_selected == null) ? (-1) : list.IndexOf(_selected));
        switch (keyData)
        {
            case Keys.Escape:
                Close();
                return true;
            case Keys.Up:
            case Keys.Down:
                {
                    if (list.Count <= 0 || FindForm()?.ActiveControl is TextBoxBase)
                    {
                        break;
                    }

                    int num2;
                    for (num2 = Math.Clamp(num + ((keyData == Keys.Down) ? 1 : (-1)), 0, list.Count - 1); num2 >= 0
                        && num2 < list.Count
                        && list[num2].Kind != BackstageItemKind.Tab; num2 += ((keyData == Keys.Down) ? 1 : (-1)))
                    {
                    }

                    if (num2 >= 0 && num2 < list.Count)
                    {
                        Select(list[num2]);
                    }

                    return true;
                }
        }

        return base.ProcessCmdKey(ref msg, keyData);
    }
}
