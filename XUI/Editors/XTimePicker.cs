using System.ComponentModel;
using System.Globalization;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Editors;

/// <summary>
/// Time editor with segments (hours / minutes / seconds / AM-PM). Click a segment, then type digits,
/// use ↑/↓, the mouse wheel, the spin buttons, or drag the spin buttons vertically to scrub.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(FormatMode), nameof(ShowSeconds), nameof(MinuteIncrement))]
[Description("Segment-based time editor with typing, spin, wheel and drag-scrub.")]
public partial class XTimePicker : XEditBase
{
    private TimeSpan _value = new(9, 0, 0);
    private TimeFormatMode _mode;
    private bool _seconds;
    private int _minuteIncrement = 1;
    private int _selected;
    private string _typed = "";
    private long _typedAt;
    private TimeSpan _dragStartValue;
    private readonly List<(Seg? Seg, string Text, Rectangle Bounds)> _parts = [];

    public XTimePicker()
    {
        Cursor = Cursors.Default;
    }

    protected override Size DefaultSize => new(150, 34);
    protected override bool UsesTextBox => false;
    protected override bool AllowTextEdit => false;
    protected override int ButtonCount => 2;

    public event EventHandler? ValueChanged;

    [Category("Behavior"), Bindable(true), Description("Time of day (00:00 – 23:59:59).")]
    public TimeSpan Value
    {
        get => _value;
        set
        {
            var v = new TimeSpan(((value.Ticks % TimeSpan.TicksPerDay) + TimeSpan.TicksPerDay) % TimeSpan.TicksPerDay);
            v = new TimeSpan(v.Hours, v.Minutes, _seconds ? v.Seconds : 0);
            if (v == _value)
            {
                return;
            }

            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    private bool ShouldSerializeValue() => _value != new TimeSpan(9, 0, 0);
    private void ResetValue() => Value = new TimeSpan(9, 0, 0);

    [Category("Behavior"), DefaultValue(TimeFormatMode.Auto), Description("Auto follows the current culture.")]
    public TimeFormatMode FormatMode
    {
        get => _mode;
        set
        {
            _mode = value;
            _selected = 0;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false)]
    public bool ShowSeconds
    {
        get => _seconds;
        set
        {
            _seconds = value;
            _selected = 0;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(1), Description("Minute step for ↑/↓ and the spin buttons.")]
    public int MinuteIncrement
    {
        get => _minuteIncrement;
        set => _minuteIncrement = Math.Clamp(value, 1, 30);
    }

    private bool Is24 => _mode switch
    {
        TimeFormatMode.Hours24 => true,
        TimeFormatMode.Hours12 => false,
        _ => CultureInfo.CurrentCulture.DateTimeFormat.ShortTimePattern.Contains('H'),
    };

    private Seg[] Segments => (Is24, _seconds) switch
    {
        (true, false) => [Seg.Hour, Seg.Minute],
        (true, true) => [Seg.Hour, Seg.Minute, Seg.Second],
        (false, false) => [Seg.Hour, Seg.Minute, Seg.AmPm],
        _ => [Seg.Hour, Seg.Minute, Seg.Second, Seg.AmPm],
    };

    private string SegText(Seg s) => s switch
    {
        Seg.Hour => Is24 ? _value.Hours.ToString("00") : ((_value.Hours + 11) % 12 + 1).ToString("00"),
        Seg.Minute => _value.Minutes.ToString("00"),
        Seg.Second => _value.Seconds.ToString("00"),
        _ => _value.Hours < 12 ? CultureInfo.CurrentCulture.DateTimeFormat.AMDesignator is { Length: > 0 } am ? am : "AM"
                               : CultureInfo.CurrentCulture.DateTimeFormat.PMDesignator is { Length: > 0 } pm ? pm : "PM",
    };

    private void LayoutParts(Graphics g)
    {
        _parts.Clear();
        int x = S(10);
        int h = Height;
        var segs = Segments;
        for (int i = 0; i < segs.Length; i++)
        {
            if (i > 0)
            {
                string sep = segs[i] == Seg.AmPm ? " " : ":";
                int sw = TextRenderer.MeasureText(g, sep, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
                _parts.Add((null, sep, new Rectangle(x, 0, sw, h)));
                x += sw;
            }

            string t = SegText(segs[i]);
            int w = TextRenderer.MeasureText(g, segs[i] == Seg.AmPm ? t : "00", Font, Size.Empty, TextFormatFlags.NoPadding).Width + S(6);
            _parts.Add((segs[i], t, new Rectangle(x, 0, w, h)));
            x += w;
        }
    }

    protected override void PaintOverlay(Graphics g)
    {
        LayoutParts(g);
        var t = Theme;
        var segs = Segments;
        _selected = Math.Clamp(_selected, 0, segs.Length - 1);
        foreach (var (seg, text, r) in _parts)
        {
            bool sel = seg.HasValue && seg == segs[_selected] && (Focused || ContainsFocus);
            if (sel)
            {
                Painter.FillShape(
                    g,
                    ColorUtil.WithAlpha(t.Accent, 90),
                    new RectangleF(r.X, r.Y + Height * 0.2f, r.Width, Height * 0.6f),
                    S(3f),
                    CornerShape);
            }

            TextRenderer.DrawText(
                g,
                text,
                Font,
                r,
                EffectiveText,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
    }

    protected override void PaintButton(Graphics g, int index, Rectangle b, Color glyph, bool hot, bool pressed) =>
        Painter.Chevron(g, glyph, b, S(8f), index == 0 ? ArrowDirection.Up : ArrowDirection.Down, S(1.4f));

    protected override void OnButtonClick(int index) => Adjust(index == 0 ? 1 : -1);

    protected override bool OnButtonDown(int index, Point p)
    {
        _dragStartValue = _value;
        return true;
    }

    protected override void OnButtonDrag(int index, int deltaY)
    {
        int steps = -deltaY / S(6);
        var seg = Segments[_selected];
        Value = _dragStartValue + seg switch
        {
            Seg.Hour => TimeSpan.FromHours(steps),
            Seg.Second => TimeSpan.FromSeconds(steps),
            Seg.AmPm => TimeSpan.FromHours(12 * Math.Sign(steps)),
            _ => TimeSpan.FromMinutes(steps * _minuteIncrement),
        };
    }

    protected override void OnBodyClick(Point p)
    {
        using var g = CreateGraphics();
        LayoutParts(g);
        var segs = Segments.ToList();
        foreach (var (seg, _, r) in _parts)
        {
            if (seg.HasValue && p.X >= r.Left - S(3) && p.X <= r.Right + S(3))
            {
                _selected = segs.IndexOf(seg.Value);
                _typed = "";
                break;
            }
        }

        Invalidate();
    }

    /// <summary>
    /// Changes the selected segment by <paramref name="dir"/> steps.
    /// </summary>
    public void Adjust(int dir)
    {
        var seg = Segments[_selected];
        Value += seg switch
        {
            Seg.Hour => TimeSpan.FromHours(dir),
            Seg.Second => TimeSpan.FromSeconds(dir),
            Seg.AmPm => TimeSpan.FromHours(12),
            _ => TimeSpan.FromMinutes(dir * _minuteIncrement),
        };
    }

    protected override bool IsInputKey(Keys keyData) => (keyData & Keys.KeyCode) is Keys.Left or Keys.Right or Keys.Up or Keys.Down
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        int n = Segments.Length;
        switch (e.KeyCode)
        {
            case Keys.Left:
                _selected = (_selected - 1 + n) % n;
                _typed = "";
                break;
            case Keys.Right:
                _selected = (_selected + 1) % n;
                _typed = "";
                break;
            case Keys.Up:
                Adjust(1);
                break;
            case Keys.Down:
                Adjust(-1);
                break;
            default:
                return;
        }

        Invalidate();
        e.Handled = true;
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        var seg = Segments[_selected];
        char c = char.ToUpperInvariant(e.KeyChar);
        if (seg == Seg.AmPm)
        {
            if (c == 'A' && _value.Hours >= 12)
            {
                Value -= TimeSpan.FromHours(12);
            }

            if (c == 'P' && _value.Hours < 12)
            {
                Value += TimeSpan.FromHours(12);
            }

            e.Handled = true;
            return;
        }

        if (!char.IsDigit(c))
        {
            if (c is ':' or '.' or ' ')
            {
                _selected = Math.Min(_selected + 1, Segments.Length - 1);
                _typed = "";
                Invalidate();
            }

            return;
        }

        long now = Environment.TickCount64;
        if (now - _typedAt > 1500)
        {
            _typed = "";
        }

        _typedAt = now;
        _typed += c;
        int v = int.Parse(_typed, CultureInfo.InvariantCulture);
        int max = seg == Seg.Hour ? (Is24 ? 23 : 12) : 59;
        if (v > max)
        {
            _typed = c.ToString();
            v = c - '0';
        }

        var h = _value.Hours;
        var m = _value.Minutes;
        var s = _value.Seconds;
        switch (seg)
        {
            case Seg.Hour:
                h = Is24 ? v : (v % 12) + (h >= 12 ? 12 : 0);
                break;
            case Seg.Minute:
                m = v;
                break;
            case Seg.Second:
                s = v;
                break;
        }

        Value = new TimeSpan(h, m, s);
        if (_typed.Length >= 2 || v * 10 > max)
        {
            _typed = "";
            if (_selected < Segments.Length - 1)
            {
                _selected++;
            }
        }

        Invalidate();
        e.Handled = true;
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Adjust(Math.Sign(e.Delta));
    }
}
