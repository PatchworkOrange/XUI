using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Base for all owner-drawn XUI controls: double-buffered, DPI-aware, theme-aware,
/// hover/press tracking, timer-free animation, and never a focus rectangle.
/// </summary>
[ToolboxItem(false)]
public abstract class XControl : Control
{
    private bool _hover;
    private bool _pressed;
    private int _animationDuration = 150;
    private readonly List<AnimatedValue> _animations = [];

    protected XControl()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                 ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
        HoverProgress = CreateAnimation();
        ThemeManager.ThemeChanged += OnGlobalThemeChanged;
    }

    protected static XTheme Theme => ThemeManager.Current;

    /// <summary>
    /// 0..1 hover blend, animated.
    /// </summary>
    protected AnimatedValue HoverProgress
 { get; }

    [Category("Behavior"), DefaultValue(150)]
    [Description("Duration in milliseconds of hover/state animations. 0 disables animation.")]
    public int AnimationDuration
    {
        get => _animationDuration;
        set => _animationDuration = Math.Max(0, value);
    }

    private CornerShape _cornerShape = CornerShape.Rounded;
    private int _cornerRadius = 4;

    [Category("Appearance"), DefaultValue(CornerShape.Rounded)]
    [Description("Corner shape used by controls that support shaped rendering.")]
    public virtual CornerShape CornerShape
    {
        get => _cornerShape;
        set
        {
            _cornerShape = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(4)]
    [Description("Corner radius/size used when CornerShape is Rounded or a Cut style.")]
    public virtual int CornerRadius
    {
        get => _cornerRadius;
        set
        {
            _cornerRadius = Math.Max(0, value);
            Invalidate();
        }
    }

    private string _toolTipText = "";
    private static XToolTip? _sharedToolTip;

    // One themed tooltip serves every XUI control, so no ToolTip component has to be dropped on the form.
    private static XToolTip SharedToolTip => _sharedToolTip ??= new XToolTip();

    [Category("Appearance"), DefaultValue(""), Localizable(true)]
    [Description("Tooltip shown when the pointer rests on this control. Rendered by the themed XToolTip — no separate ToolTip component needed.")]
    public string ToolTipText
    {
        get => _toolTipText;
        set
        {
            value ??= "";
            if (_toolTipText == value)
            {
                return;
            }

            _toolTipText = value;
            if (!DesignMode)
            {
                SharedToolTip.SetToolTip(this, value);
            }
        }
    }

    [Browsable(false)]
    protected bool IsHovered => _hover;

    [Browsable(false)]
    protected bool IsPressed => _pressed;

    protected VisualState State =>
        !Enabled ? VisualState.Disabled :
        _pressed ? VisualState.Pressed :
        _hover ? VisualState.Hover : VisualState.Normal;

    protected AnimatedValue CreateAnimation(float initial = 0)
    {
        var a = new AnimatedValue(initial);
        _animations.Add(a);
        return a;
    }

    /// <summary>
    /// No focus rectangles anywhere. State visuals communicate focus/hover instead.
    /// </summary>
    protected override bool ShowFocusCues => false;

    protected override bool ShowKeyboardCues => false;

    protected int S(int logical) => (int)Math.Round(logical * DeviceDpi / 96f);
    protected float S(float logical) => logical * DeviceDpi / 96f;

    protected sealed override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.HighQuality();
        PaintControl(e);
        base.OnPaint(e);
        if (_animations.Exists(a => a.IsAnimating))
        {
            FramePacer.EndFrame();
            Invalidate();
        }
    }

    protected abstract void PaintControl(PaintEventArgs e);

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        HoverProgress.AnimateTo(1, _animationDuration);
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        _pressed = false;
        HoverProgress.AnimateTo(0, _animationDuration);
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button == MouseButtons.Left)
        {
            _pressed = true;
            Invalidate();
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_pressed)
        {
            _pressed = false;
            Invalidate();
        }
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        if (!Enabled)
        {
            _hover = _pressed = false;
            HoverProgress.Snap(0);
        }

        Invalidate();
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

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    private void OnGlobalThemeChanged(object? sender, EventArgs e)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            BeginInvoke(() => OnThemeChanged());
            return;
        }

        OnThemeChanged();
    }

    /// <summary>
    /// Called when <see cref="ThemeManager.Current"/> changes.
    /// </summary>
    protected virtual void OnThemeChanged() => Invalidate();

    protected StateColors NewColors() => new(() => Invalidate());

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            ThemeManager.ThemeChanged -= OnGlobalThemeChanged;
            if (_sharedToolTip != null && _toolTipText.Length > 0)
            {
                _sharedToolTip.SetToolTip(this, string.Empty);
            }
        }

        base.Dispose(disposing);
    }
}
