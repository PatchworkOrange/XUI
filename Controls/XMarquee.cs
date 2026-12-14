using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using XUI.Drawing;

namespace XUI.Controls;

/// <summary>
/// A smooth, timer-free scrolling text ticker. The text loops seamlessly and only animates while
/// <see cref="Active"/> is on and the control is visible. Speed is in logical pixels per second.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Text), nameof(Active), nameof(ScrollSpeed), nameof(Gap), nameof(Direction), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(Text))]
[Description("Smoothly scrolling text ticker (marquee). Timer-free and theme-aware.")]
public class XMarquee : XControl
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly AnimatedValue _loop;
    private bool _active = true;
    private int _speed = 60;
    private int _gap = 48;
    private MarqueeDirection _direction = MarqueeDirection.RightToLeft;

    public XMarquee()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        _loop = CreateAnimation();
        _loop.Easing = Easing.Linear;
    }

    protected override Size DefaultSize => new(240, 28);

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
    [Category("Appearance"), Localizable(true)]
    [AllowNull]
    public override string Text
    {
        get => base.Text;
        set
        {
            base.Text = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Whether the text is scrolling.")]
    public bool Active
    {
        get => _active;
        set
        {
            if (_active == value)
            {
                return;
            }

            _active = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(60), Description("Scroll speed in logical pixels per second.")]
    public int ScrollSpeed
    {
        get => _speed;
        set
        {
            _speed = Math.Max(1, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(48), Description("Gap between repeats of the text, in logical pixels.")]
    public int Gap
    {
        get => _gap;
        set
        {
            _gap = Math.Max(0, value);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(MarqueeDirection.RightToLeft)]
    public MarqueeDirection Direction
    {
        get => _direction;
        set
        {
            _direction = value;
            Invalidate();
        }
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        string text = Text ?? "";
        if (text.Length == 0)
        {
            return;
        }

        Size ts = TextRenderer.MeasureText(g, text, Font, Size.Empty, TextFormatFlags.NoPadding);
        int unit = ts.Width + S(_gap);
        if (unit <= 0)
        {
            return;
        }

        bool run = _active && Enabled;
        if (run && !_loop.IsAnimating)
        {
            _loop.AnimateTo(_loop.Target >= 1 ? 0 : 1, 1000);
        }

        double travelled = run ? _clock.Elapsed.TotalSeconds * S(_speed) : 0;
        int offset = (int)(travelled % unit);

        int y = (Height - ts.Height) / 2;
        Color fore = Enabled ? Theme.Text : Theme.TextDisabled;
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

        // draw enough copies to cover the width, shifted by the running offset
        int startX = _direction == MarqueeDirection.RightToLeft ? -offset : offset - unit;
        for (int x = startX; x < Width; x += unit)
        {
            TextRenderer.DrawText(g, text, Font, new Point(x, y), fore, flags);
        }
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (Visible)
        {
            Invalidate();
        }
    }
}
