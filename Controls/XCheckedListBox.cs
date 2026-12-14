using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Flat themed checked list box: owner-drawn check boxes and rows in theme colors,
/// 1px themed border, no focus rectangle. All CheckedListBox behaviour (ItemCheck,
/// CheckOnClick, selection) is the stock control's.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(CheckOnClick), nameof(BorderColor), nameof(BorderWidth), nameof(IntegralHeight))]
[Description("Flat themed checked list box.")]
public class XCheckedListBox : CheckedListBox
{
    private Color _borderColor = Color.Empty;
    private int _borderWidth = 1;
    private int _hotIndex = -1;

    public XCheckedListBox()
    {
        DoubleBuffered = true;
        DrawMode = DrawMode.OwnerDrawFixed;
        BorderStyle = BorderStyle.None;
        IntegralHeight = false;
        var t = ThemeManager.Current;
        if (!t.Window.IsEmpty)
        {
            BackColor = t.Window;
        }

        if (!t.Text.IsEmpty)
        {
            ForeColor = t.Text;
        }
    }

    [Category("Appearance")]
    [Description("Border color. Empty = theme border.")]
    public Color BorderColor
    {
        get => _borderColor;
        set
        {
            _borderColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeBorderColor() => !_borderColor.IsEmpty;
    private void ResetBorderColor() => BorderColor = Color.Empty;

    [Category("Appearance"), DefaultValue(1)]
    [Description("Border width in pixels (1 = super flat). 0 = no border.")]
    public int BorderWidth
    {
        get => _borderWidth;
        set
        {
            _borderWidth = Math.Clamp(value, 0, 16);
            Invalidate();
        }
    }

    protected override bool ShowFocusCues => false;
    protected override bool ShowKeyboardCues => false;

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int idx = IndexFromPoint(e.Location);
        if (idx != _hotIndex)
        {
            _hotIndex = idx;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hotIndex != -1)
        {
            _hotIndex = -1;
            Invalidate();
        }
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index >= 0 && e.Index < Items.Count)
        {
            var g = e.Graphics;
            var t = ThemeManager.Current;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            bool hot = e.Index == _hotIndex && Enabled;
            var back = selected ? t.Accent : hot ? t.SurfaceHover : BackColor;
            using (var b = new SolidBrush(back))
            {
                g.FillRectangle(b, e.Bounds);
            }

            int s = Math.Min(14, Math.Max(10, e.Bounds.Height - 6));
            var box = new Rectangle(e.Bounds.Left + 4, e.Bounds.Top + (e.Bounds.Height - s) / 2, s, s);
            bool check = GetItemChecked(e.Index);
            if (check)
            {
                using var b = new SolidBrush(selected ? t.AccentText : t.Accent);
                g.FillRectangle(b, box);
            }

            using (var p = new Pen(selected ? t.AccentText : t.Border, 1))
            {
                g.DrawRectangle(p, box);
            }

            if (check)
            {
                using var p = new Pen(selected ? t.Accent : t.AccentText, Math.Max(1.4f, s / 9f))
                {
                    StartCap = LineCap.Round,
                    EndCap = LineCap.Round,
                };
                float fx = box.Left;
                float fy = box.Top;
                g.DrawLines(p, new[]
                {
                    new PointF(fx + s * 0.22f, fy + s * 0.52f),
                    new PointF(fx + s * 0.44f, fy + s * 0.74f),
                    new PointF(fx + s * 0.82f, fy + s * 0.26f),
                });
            }

            var textRect = new Rectangle(box.Right + 6, e.Bounds.Top, Math.Max(0, e.Bounds.Right - box.Right - 8), e.Bounds.Height);
            TextRenderer.DrawText(g, GetItemText(Items[e.Index]) ?? "", Font, textRect,
                selected ? t.AccentText : ForeColor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding);
        }

        base.OnDrawItem(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_borderWidth <= 0)
        {
            return;
        }

        var c = _borderColor.IsEmpty ? ThemeManager.Current.Border : _borderColor;
        if (c.IsEmpty)
        {
            c = Color.Gray;
        }

        using var pen = new Pen(c, _borderWidth);
        var r = new Rectangle(_borderWidth / 2, _borderWidth / 2, Math.Max(0, Width - _borderWidth), Math.Max(0, Height - _borderWidth));
        e.Graphics.DrawRectangle(pen, r);
    }
}
