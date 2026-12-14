using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

[Docking(DockingBehavior.Ask)]
[Designer(typeof(XUI.Design.XPanelDesigner))]
[XUI.Design.SmartTag(nameof(CornerShape), nameof(CornerRadius), nameof(BorderWidth), nameof(FillColor), nameof(BorderColor), nameof(TransparentFill))]
[Description("Themed container with rounded corners, border and gradient.")]
public class XPanel : Panel
{
    private int _radius = 6;
    private int _borderWidth = 1;
    private Color _fill;
    private Color _fillEnd;
    private Color _border;
    private float _gradientAngle = 90f;
    private bool _transparentFill;
    private CornerShape _cornerShape = CornerShape.Rounded;

    public XPanel()
    {
        SetStyle(
            ControlStyles.AllPaintingInWmPaint
                | ControlStyles.OptimizedDoubleBuffer
                | ControlStyles.ResizeRedraw
                | ControlStyles.UserPaint
                | ControlStyles.SupportsTransparentBackColor,
            true);
        ThemeManager.ThemeChanged += OnTheme;
        Padding = new Padding(8);
    }

    [DefaultValue(typeof(Padding), "8, 8, 8, 8")]
    public new Padding Padding
    {
        get => base.Padding;
        set => base.Padding = value;
    }

    [Category("Appearance"), DefaultValue(6)]
    public int CornerRadius
    {
        get => _radius;
        set
        {
            _radius = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(CornerShape.Rounded)]
    public CornerShape CornerShape
    {
        get => _cornerShape;
        set
        {
            _cornerShape = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(1)]
    public int BorderWidth
    {
        get => _borderWidth;
        set
        {
            _borderWidth = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Colors"), Description("Fill color. Empty = theme surface.")]
    public Color FillColor
    {
        get => _fill;
        set
        {
            _fill = value;
            Invalidate(true);
        }
    }

    [Category("Colors"), Description("Gradient end. Empty = solid fill.")]
    public Color FillColorEnd
    {
        get => _fillEnd;
        set
        {
            _fillEnd = value;
            Invalidate();
        }
    }

    [Category("Colors"), Description("Border color. Empty = theme border.")]
    public Color BorderColor
    {
        get => _border;
        set
        {
            _border = value;
            Invalidate();
        }
    }

    [Category("Colors"), DefaultValue(90f)]
    public float GradientAngle
    {
        get => _gradientAngle;
        set
        {
            _gradientAngle = value;
            Invalidate();
        }
    }

    [Category("Colors"), DefaultValue(false), Description("Don't fill; only draw the border on the parent's background.")]
    public bool TransparentFill
    {
        get => _transparentFill;
        set
        {
            _transparentFill = value;
            Invalidate(true);
        }
    }

    private bool ShouldSerializeFillColor() => !_fill.IsEmpty;
    private bool ShouldSerializeFillColorEnd() => !_fillEnd.IsEmpty;
    private bool ShouldSerializeBorderColor() => !_border.IsEmpty;
    private void ResetFillColor() => FillColor = Color.Empty;
    private void ResetFillColorEnd() => FillColorEnd = Color.Empty;
    private void ResetBorderColor() => BorderColor = Color.Empty;

    [Browsable(false), EditorBrowsable(EditorBrowsableState.Never), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public new BorderStyle BorderStyle
    {
        get => BorderStyle.None;
        set
        {
        }
    }

    protected Color EffectiveFill => _transparentFill
        ? (Parent?.BackColor ?? ThemeManager.Current.Window)
        : _fill.Or(ThemeManager.Current.Surface);

    /// <summary>
    /// Children inherit the panel fill as their background.
    /// </summary>
    public override Color BackColor
    {
        get => EffectiveFill;
        set
        {
            if (!value.IsEmpty && value != Color.Transparent)
            {
                FillColor = value;
            }
        }
    }

    private bool ShouldSerializeBackColor() => false;

    /// <summary>
    /// No focus rectangles anywhere (matches <see cref="XControl"/>).
    /// </summary>
    protected override bool ShowFocusCues => false;

    protected override bool ShowKeyboardCues => false;

    protected int S(int v) => (int)Math.Round(v * DeviceDpi / 96f);
    protected float S(float v) => v * DeviceDpi / 96f;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        base.OnPaintBackground(e);
        var parentBack = Parent?.BackColor ?? ThemeManager.Current.Window;
        using (var b = new SolidBrush(parentBack))
        {
            e.Graphics.FillRectangle(b, ClientRectangle);
        }

        e.Graphics.HighQuality();
        var r = new RectangleF(0, 0, Width, Height);
        float radius = S((float)_radius);
        if (!_transparentFill)
        {
            if (_fillEnd.IsEmpty)
            {
                Painter.FillShape(e.Graphics, EffectiveFill, r, radius, _cornerShape);
            }
            else
            {
                using var path = ShapePath.Create(r, radius, _cornerShape);
                using var brush = new System.Drawing.Drawing2D.LinearGradientBrush(
                    RectangleF.Inflate(r, 1, 1),
                    EffectiveFill,
                    _fillEnd,
                    _gradientAngle);
                e.Graphics.FillPath(brush, path);
            }
        }

        if (_borderWidth > 0)
        {
            Painter.DrawShape(e.Graphics, _border.Or(ThemeManager.Current.Border), S((float)_borderWidth), r, radius, _cornerShape);
        }
    }

    protected virtual void OnThemeChanged() => Invalidate(true);

    private void OnTheme(object? s, EventArgs e)
    {
        if (!IsDisposed)
        {
            OnThemeChanged();
        }
    }
}
