using System.ComponentModel;
using XUI.Drawing;
using XUI.Navigation;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A themed segmented control (like a horizontal pill of mutually-exclusive options). Each segment can carry a
/// glyph and text; one is selected at a time. Timer-free hover animation via the base control.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(SelectedIndexChanged)), DefaultProperty(nameof(Items))]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[Design.SmartTag(nameof(Items), nameof(SelectedIndex), nameof(CornerRadius))]
[Description("Themed segmented control: a row of mutually-exclusive options, each with optional glyph and text.")]
public class XSegmentedControl : XControl
{
    private readonly List<(string Text, string Glyph)> _segs = [];
    private string _items = "";
    private int _selected;
    private int _hot = -1;

    public XSegmentedControl()
    {
        SetStyle(ControlStyles.Selectable, true);
        TabStop = true;
        AnimationDuration = 0;
        Size = new Size(260, 34);
    }

    protected override Size DefaultSize => new(260, 34);

    public event EventHandler? SelectedIndexChanged;

    [Category("Data"), DefaultValue(""), Localizable(true)]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    [Description("One segment per line: Text, or Text|glyph (e.g. Grid|E80A).")]
    public string Items
    {
        get => _items;
        set
        {
            _items = value ?? "";
            _segs.Clear();
            foreach (var (_, text, glyph) in GlyphPainter.ParseOutline(_items))
            {
                _segs.Add((text, glyph));
            }

            if (_selected >= _segs.Count)
            {
                _selected = Math.Max(0, _segs.Count - 1);
            }

            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0)]
    public int SelectedIndex
    {
        get => _selected;
        set
        {
            int v = _segs.Count == 0 ? 0 : Math.Clamp(value, 0, _segs.Count - 1);
            if (v == _selected)
            {
                return;
            }

            _selected = v;
            Invalidate();
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Browsable(false)]
    public string? SelectedText => _selected >= 0 && _selected < _segs.Count ? _segs[_selected].Text : null;

    [Category("Appearance"), DefaultValue(6)]
    public override int CornerRadius
    {
        get => base.CornerRadius;
        set => base.CornerRadius = value;
    }

    private int SegWidth => _segs.Count > 0 ? Width / _segs.Count : Width;

    private int SegmentAt(Point p) => _segs.Count == 0 ? -1 : Math.Clamp(p.X / Math.Max(1, SegWidth), 0, _segs.Count - 1);

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var rect = new RectangleF(0, 0, Width, Height);
        float r = S((float)CornerRadius);
        Painter.FillShape(g, t.SurfaceAlt.Or(t.Surface), rect, r, CornerShape);
        Painter.DrawShape(g, t.Border, S(1f), rect, r, CornerShape);

        int w = SegWidth;
        for (int i = 0; i < _segs.Count; i++)
        {
            var seg = new Rectangle(i * w, 0, i == _segs.Count - 1 ? Width - i * w : w, Height);
            bool sel = i == _selected;
            bool hot = i == _hot && !sel;
            if (sel)
            {
                Painter.FillShape(g, t.Accent, Rectangle.Inflate(seg, -S(2), -S(2)), S((float)Math.Max(0, CornerRadius - 2)), CornerShape);
            }
            else if (hot)
            {
                Painter.FillShape(
                    g,
                    t.SurfaceHover,
                    Rectangle.Inflate(seg, -S(2), -S(2)),
                    S((float)Math.Max(0, CornerRadius - 2)),
                    CornerShape);
            }

            if (i > 0 && !sel && i != _selected + 1)
            {
                using (var p = new Pen(ColorUtil.WithAlpha(t.Border, 120)))
                {
                    g.DrawLine(p, seg.Left, S(7), seg.Left, Height - S(7));
                }
            }

            Color fg = sel ? t.AccentText : t.Text;
            var (text, glyph) = _segs[i];
            var content = Rectangle.Inflate(seg, -S(6), 0);
            if (GlyphPainter.Resolve(glyph).Length > 0)
            {
                int gsz = S(16);
                bool hasText = text.Length > 0;
                var gr = hasText ? new Rectangle(content.Left, content.Top, gsz + S(4), content.Height) : content;
                GlyphPainter.Draw(g, glyph, hasText ? gr : content, fg, gsz);
                if (hasText)
                {
                    TextRenderer.DrawText(g, text, Font, new Rectangle(gr.Right, content.Top, content.Right - gr.Right, content.Height), fg,
                                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                }
            }
            else
            {
                TextRenderer.DrawText(g, text, Font, content, fg,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = SegmentAt(e.Location);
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
        int i = SegmentAt(e.Location);
        if (i >= 0)
        {
            SelectedIndex = i;
        }
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode == Keys.Left)
        {
            SelectedIndex--;
            e.Handled = true;
        }
        else if (e.KeyCode == Keys.Right)
        {
            SelectedIndex++;
            e.Handled = true;
        }
    }
}
