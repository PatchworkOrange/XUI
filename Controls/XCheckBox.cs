using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed check box with optional indeterminate state.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(CheckedChanged)), DefaultProperty(nameof(Checked))]
[Designer(typeof(XUI.Design.XCheckControlDesigner))]
[Description("Themed check box with animated check mark and optional third state.")]
public class XCheckBox : XCheckControlBase
{
    private CheckState _state = CheckState.Unchecked;
    private bool _threeState;

    // uses base CornerRadius/CornerShape for box rendering
    private int _radius = 4;

    public XCheckBox()
    {
        Text = "Check box";
    }

    public event EventHandler? CheckStateChanged;

    [Category("Behavior"), DefaultValue(false)]
    public bool ThreeState
    {
        get => _threeState;
        set => _threeState = value;
    }

    [Category("Appearance"), DefaultValue(4)]
    public int BoxCornerRadius
    {
        get => (int)CornerRadius;
        set
        {
            CornerRadius = value;
            _radius = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(CheckState.Unchecked), Bindable(true)]
    public CheckState CheckState
    {
        get => _state;
        set
        {
            if (_state == value)
            {
                return;
            }

            _state = value;
            base.Checked = value != CheckState.Unchecked;
            CheckStateChanged?.Invoke(this, EventArgs.Empty);
            Invalidate();
        }
    }

    public override bool Checked
    {
        get => base.Checked;
        set => CheckState = value ? CheckState.Checked : CheckState.Unchecked;
    }

    protected override void OnClick(EventArgs e)
    {
        CheckState = _state switch
        {
            CheckState.Unchecked => CheckState.Checked,
            CheckState.Checked => _threeState ? CheckState.Indeterminate : CheckState.Unchecked,
            _ => CheckState.Unchecked,
        };
        base.OnClick(e);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var (box, text) = LayoutParts();
        float p = CheckProgress.Value;
        float h = HoverProgress.Value;
        var rf = new RectangleF(box.X, box.Y, box.Width, box.Height);
        float radius = S((float)CornerRadius);
        var fill = Enabled ? CheckedFill : Theme.TextDisabled;
        if (IsHovered && Enabled)
        {
            fill = ColorUtil.Blend(fill, ColorUtil.Lighten(fill, .12f), h);
        }

        Painter.FillShape(g, BoxFill(State, h), rf, radius, CornerShape);
        if (p < 1)
        {
            Painter.DrawShape(g, BoxBorder(State, h), S(1.2f), rf, radius, CornerShape);
        }

        if (p > 0)
        {
            Painter.FillShape(g, ColorUtil.WithAlpha(fill, (int)(255 * Math.Clamp(p, 0, 1))), rf, radius, CornerShape);
            using var pen = new Pen(MarkColor, S(1.8f))
            {
                StartCap = System.Drawing.Drawing2D.LineCap.Round,
                EndCap = System.Drawing.Drawing2D.LineCap.Round,
                LineJoin = System.Drawing.Drawing2D.LineJoin.Round
            };
            float s = box.Width;
            if (_state == CheckState.Indeterminate)
            {
                g.DrawLine(pen, box.X + s * 0.28f, box.Y + s / 2, box.X + s * 0.72f, box.Y + s / 2);
            }
            else
            {
                var a = new PointF(box.X + s * 0.25f, box.Y + s * 0.52f);
                var b = new PointF(box.X + s * 0.43f, box.Y + s * 0.70f);
                var c = new PointF(box.X + s * 0.76f, box.Y + s * 0.32f);
                float k = Math.Clamp(p, 0, 1);
                if (k < 0.5f)
                {
                    g.DrawLine(pen, a, Lerp(a, b, k * 2));
                }
                else
                {
                    g.DrawLines(pen, [a, b, Lerp(b, c, (k - 0.5f) * 2)]);
                }
            }
        }

        PaintText(g, text);
    }

    private static PointF Lerp(PointF a, PointF b, float t) => new(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t);
}
