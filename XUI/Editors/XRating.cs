using System.ComponentModel;
using System.Drawing.Drawing2D;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// Star / heart / circle rating with half steps, hover preview and keyboard control.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(Value), nameof(Maximum), nameof(AllowHalf), nameof(Shape), nameof(ItemSize), nameof(ReadOnly))]
[Description("Rating control (stars, hearts, circles) with half steps.")]
public class XRating : XControl
{
    private float _value;
    private float _hover = -1;
    private int _max = 5;
    private int _size = 22;
    private int _spacing = 4;
    private bool _half = true;
    private bool _readOnly;
    private bool _allowClear = true;
    private RatingShape _shape;
    private Color _fill;
    private Color _empty;

    public XRating()
    {
        SetStyle(ControlStyles.Selectable, true);
        Cursor = Cursors.Hand;
        AnimationDuration = 0;
        base.AutoSize = true;
    }

    [Category("Layout"), DefaultValue(true), Browsable(true), EditorBrowsable(EditorBrowsableState.Always), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Description("Size to fit Maximum × ItemSize.")]
    public override bool AutoSize
    {
        get => base.AutoSize;
        set
        {
            base.AutoSize = value;
            FitSize();
        }
    }

    private void FitSize()
    {
        if (AutoSize)
        {
            Size = GetPreferredSize(Size.Empty);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        FitSize();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        FitSize();
    }

    protected override Size DefaultSize => new(140, 30);

    public event EventHandler? ValueChanged;

    [Category("Behavior"), DefaultValue(0f), Bindable(true)]
    public float Value
    {
        get => _value;
        set
        {
            var v = Math.Clamp(_half ? MathF.Round(value * 2) / 2 : MathF.Round(value), 0, _max);
            if (v == _value)
            {
                return;
            }

            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Behavior"), DefaultValue(5)]
    public int Maximum
    {
        get => _max;
        set
        {
            _max = Math.Clamp(value, 1, 20);
            Value = _value;
            FitSize();
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool AllowHalf
    {
        get => _half;
        set
        {
            _half = value;
            Value = _value;
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ReadOnly
    {
        get => _readOnly;
        set
        {
            _readOnly = value;
            Cursor = value ? Cursors.Default : Cursors.Hand;
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Clicking the current value clears it.")]
    public bool AllowClear
    {
        get => _allowClear;
        set => _allowClear = value;
    }

    [Category("Appearance"), DefaultValue(RatingShape.Star)]
    public RatingShape Shape
    {
        get => _shape;
        set
        {
            _shape = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(22)]
    public int ItemSize
    {
        get => _size;
        set
        {
            _size = Math.Clamp(value, 8, 96);
            FitSize();
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(4)]
    public int ItemSpacing
    {
        get => _spacing;
        set
        {
            _spacing = Math.Max(0, value);
            FitSize();
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color FillColor
    {
        get => _fill;
        set
        {
            _fill = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color EmptyColor
    {
        get => _empty;
        set
        {
            _empty = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeFillColor() => !_fill.IsEmpty;
    private bool ShouldSerializeEmptyColor() => !_empty.IsEmpty;
    private void ResetFillColor() => FillColor = Color.Empty;
    private void ResetEmptyColor() => EmptyColor = Color.Empty;

    public override Size GetPreferredSize(Size proposedSize) => new(_max * S(_size) + (_max - 1) * S(_spacing) + S(4), S(_size) + S(6));

    private RectangleF ItemRect(int i)
    {
        float s = S((float)_size);
        float sp = S((float)_spacing);
        return new RectangleF(S(2f) + i * (s + sp), (Height - s) / 2, s, s);
    }

    private static GraphicsPath ShapePath(RatingShape shape, RectangleF r)
    {
        var p = new GraphicsPath();
        float cx = r.X + r.Width / 2;
        float cy = r.Y + r.Height / 2;
        switch (shape)
        {
            case RatingShape.Circle:
                p.AddEllipse(RectangleF.Inflate(r, -r.Width * 0.08f, -r.Height * 0.08f));
                break;
            case RatingShape.Heart:
                float w = r.Width;
                float h = r.Height;
                float x = r.X;
                float y = r.Y;
                p.AddBezier(cx, y + h * 0.95f, x - w * 0.15f, y + h * 0.55f, x + w * 0.05f, y + h * 0.02f, cx, y + h * 0.28f);
                p.AddBezier(cx, y + h * 0.28f, x + w * 0.95f, y + h * 0.02f, x + w * 1.15f, y + h * 0.55f, cx, y + h * 0.95f);
                p.CloseFigure();
                break;
            default:
                var pts = new PointF[10];
                for (int k = 0; k < 10; k++)
                {
                    double ang = -Math.PI / 2 + k * Math.PI / 5;
                    float rad = (k % 2 == 0 ? 0.5f : 0.21f) * r.Width;
                    pts[k] = new PointF(cx + rad * (float)Math.Cos(ang), cy + rad * (float)Math.Sin(ang) + r.Height * 0.04f);
                }

                p.AddPolygon(pts);
                break;
        }

        return p;
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var fill = Enabled ? _fill.Or(_shape == RatingShape.Heart ? t.Danger : t.Warning) : t.TextDisabled;
        var empty = _empty.Or(ColorUtil.WithAlpha(t.TextMuted, 90));
        float shown = _hover >= 0 && !_readOnly ? _hover : _value;
        for (int i = 0; i < _max; i++)
        {
            var r = ItemRect(i);
            using var path = ShapePath(_shape, r);
            using (var eb = new SolidBrush(empty))
            {
                g.FillPath(eb, path);
            }

            float f = Math.Clamp(shown - i, 0, 1);
            if (f <= 0)
            {
                continue;
            }

            var state = g.Save();
            g.SetClip(new RectangleF(r.X, r.Y - 2, r.Width * f, r.Height + 4));
            using (var fb = new SolidBrush(_hover >= 0 && !_readOnly ? ColorUtil.Blend(fill, t.Text, 0.12f) : fill))
            {
                g.FillPath(fb, path);
            }

            g.Restore(state);
        }

        if (Focused)
        {
            Painter.DrawShape(g, ColorUtil.WithAlpha(t.Accent, 120), S(1f), new RectangleF(0, 0, Width, Height), S(4f), CornerShape);
        }
    }

    private float ValueAt(Point p)
    {
        for (int i = 0; i < _max; i++)
        {
            var r = ItemRect(i);
            if (p.X <= r.Right + S(_spacing) / 2f)
            {
                float frac = Math.Clamp((p.X - r.X) / r.Width, 0, 1);
                return i + (_half ? (frac <= 0.5f ? 0.5f : 1f) : 1f);
            }
        }

        return _max;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_readOnly)
        {
            return;
        }

        float v = ValueAt(e.Location);
        if (v != _hover)
        {
            _hover = v;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = -1;
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (_readOnly || e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        float v = ValueAt(e.Location);
        Value = _allowClear && v == _value ? 0 : v;
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Left or Keys.Right || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (_readOnly)
        {
            return;
        }

        float step = _half ? 0.5f : 1f;
        switch (e.KeyCode)
        {
            case Keys.Left or Keys.Down:
                Value -= step;
                break;
            case Keys.Right or Keys.Up:
                Value += step;
                break;
            case Keys.Home:
                Value = 0;
                break;
            case Keys.End:
                Value = _max;
                break;
            case >= Keys.D0 and <= Keys.D9:
                Value = e.KeyCode - Keys.D0;
                break;
            default:
                return;
        }

        e.Handled = true;
    }
}
