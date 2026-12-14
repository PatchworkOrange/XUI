using System.ComponentModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Drawing.Drawing2D;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// A small LED-style status lamp with an optional caption, handy next to connection, service or device state.
/// Can pulse when <see cref="Blink"/> is on (timer-free, paced to the display). The lamp colour comes from
/// <see cref="State"/>, or from <see cref="Color"/> when set.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[XUI.Design.SmartTag(nameof(Text), nameof(State), nameof(Blink), nameof(LampSize), nameof(Color), nameof(CornerShape), nameof(CornerRadius))]
[DefaultProperty(nameof(State))]
[Description("LED-style status lamp with optional caption and pulsing blink.")]
public class XStatusLight : XControl
{
    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private readonly AnimatedValue _loop;
    private StatusLightState _state = StatusLightState.Off;
    private bool _blink;
    private int _lampSize = 12;
    private Color _color = Color.Empty;

    public XStatusLight()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor, true);
        AnimationDuration = 0;
        _loop = CreateAnimation();
        _loop.Easing = Easing.Linear;
    }

    protected override Size DefaultSize => new(96, 20);

    [Browsable(true), EditorBrowsable(EditorBrowsableState.Always)]
    [Category("Appearance"), Localizable(true), Description("Caption drawn to the right of the lamp.")]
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

    [Category("Appearance"), DefaultValue(StatusLightState.Off)]
    public new StatusLightState State
    {
        get => _state;
        set
        {
            _state = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Pulse the lamp on and off.")]
    public bool Blink
    {
        get => _blink;
        set
        {
            if (_blink == value)
            {
                return;
            }

            _blink = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(12), Description("Lamp diameter in logical pixels.")]
    public int LampSize
    {
        get => _lampSize;
        set
        {
            _lampSize = Math.Max(4, value);
            Invalidate();
        }
    }

    [Category("Appearance")]
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    [Description("Explicit lamp colour. Empty = colour from State.")]
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeColor() => !_color.IsEmpty;

    private void ResetColor()
    {
        _color = Color.Empty;
        Invalidate();
    }

    private Color LampColor() => !_color.IsEmpty ? _color : _state switch
    {
        StatusLightState.On => Theme.Success,
        StatusLightState.Info => Theme.Accent,
        StatusLightState.Success => Theme.Success,
        StatusLightState.Warning => Theme.Warning,
        StatusLightState.Danger => Theme.Danger,
        _ => Theme.TextDisabled,
    };

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        float d = S(_lampSize);
        float cx = d / 2f + S(2);
        float cy = Height / 2f;
        Color baseCol = Enabled ? LampColor() : Theme.TextDisabled;

        float intensity = 1f;
        bool run = _blink && Enabled && _state != StatusLightState.Off;
        if (run)
        {
            if (!_loop.IsAnimating)
            {
                _loop.AnimateTo(_loop.Target >= 1 ? 0 : 1, 1100);
            }

            double t = _clock.Elapsed.TotalMilliseconds % 1100 / 1100;      // 0..1
            intensity = 0.35f + 0.65f * (float)((Math.Sin(t * Math.PI * 2) + 1) / 2);
        }

        bool lit = _state != StatusLightState.Off;
        // soft glow
        if (lit && intensity > 0.05f)
        {
            float gr = d * 1.9f;
            using var glow = new GraphicsPath();
            glow.AddEllipse(cx - gr / 2, cy - gr / 2, gr, gr);
            using var pgb = new PathGradientBrush(glow)
            {
                CenterColor = ColorUtil.WithAlpha(baseCol, (int)(120 * intensity)),
                SurroundColors = [Color.FromArgb(0, baseCol)],
            };
            g.FillPath(pgb, glow);
        }

        // lamp body
        Color body = lit ? ColorUtil.WithAlpha(baseCol, (int)(255 * (0.55f + 0.45f * intensity))) : Theme.SurfaceAlt;
        using (var b = new SolidBrush(body))
        {
            g.FillEllipse(b, cx - d / 2, cy - d / 2, d, d);
        }

        // specular highlight
        if (lit)
        {
            using var hi = new SolidBrush(ColorUtil.WithAlpha(Color.White, (int)(110 * intensity)));
            g.FillEllipse(hi, cx - d / 2 + d * 0.18f, cy - d / 2 + d * 0.14f, d * 0.4f, d * 0.32f);
        }

        using (var pen = new Pen(ColorUtil.WithAlpha(Theme.Border, 160), 1f))
        {
            g.DrawEllipse(pen, cx - d / 2, cy - d / 2, d, d);
        }

        string cap = Text ?? "";
        if (cap.Length > 0)
        {
            var textRect = new Rectangle((int)(cx + d / 2 + S(6)), 0, Width - (int)(cx + d / 2 + S(6)), Height);
            TextRenderer.DrawText(g, cap, Font, textRect, Enabled ? Theme.Text : Theme.TextDisabled,
                TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPrefix);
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
