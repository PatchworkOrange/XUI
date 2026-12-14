using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Fluent-style themed scroll bar: thin thumb that widens on hover, page-click on the track,
/// thumb dragging, wheel support. Used by the code editor and image box; usable on its own.
/// </summary>
[ToolboxItem(true)]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[Design.SmartTag(nameof(Orientation), nameof(Minimum), nameof(Maximum), nameof(Value), nameof(LargeChange), nameof(SmallChange), nameof(ThumbColor), nameof(TrackColor))]
[DefaultEvent(nameof(Scroll)), DefaultProperty(nameof(Value))]
[Description("Themed thin scroll bar that expands on hover.")]
public class XScrollBar : XControl
{
    private Orientation _orientation = Orientation.Vertical;
    private int _min;
    private int _max = 100;
    private int _value;
    private int _large = 10;
    private int _small = 1;
    private Color _thumb;
    private Color _track;
    private bool _dragging;
    private bool _alwaysExpanded;
    private int _dragOffset;

    public XScrollBar()
    {
        SetStyle(ControlStyles.Selectable, false);
        TabStop = false;
        Cursor = Cursors.Default;
    }

    protected override Size DefaultSize => new(14, 120);

    public event ScrollEventHandler? Scroll;
    public event EventHandler? ValueChanged;

    [Category("Behavior"), DefaultValue(Orientation.Vertical)]
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            _orientation = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(0)]
    public int Minimum
    {
        get => _min;
        set
        {
            _min = value;
            Clamp();
        }
    }

    [Category("Behavior"), DefaultValue(100)]
    public int Maximum
    {
        get => _max;
        set
        {
            _max = value;
            Clamp();
        }
    }

    [Category("Behavior"), DefaultValue(10), Description("Visible portion (thumb size), like ScrollBar.LargeChange.")]
    public int LargeChange
    {
        get => _large;
        set
        {
            _large = Math.Max(1, value);
            Clamp();
        }
    }

    [Category("Behavior"), DefaultValue(1)]
    public int SmallChange
    {
        get => _small;
        set => _small = Math.Max(1, value);
    }

    [Category("Behavior"), DefaultValue(0)]
    public int Value
    {
        get => _value;
        set
        {
            int v = Math.Clamp(value, _min, MaxValue);
            if (v == _value)
            {
                return;
            }

            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Always draw the wide thumb (no thin idle state).")]
    public bool AlwaysExpanded
    {
        get => _alwaysExpanded;
        set
        {
            _alwaysExpanded = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color ThumbColor
    {
        get => _thumb;
        set
        {
            _thumb = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color TrackColor
    {
        get => _track;
        set
        {
            _track = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeThumbColor() => !_thumb.IsEmpty;
    private bool ShouldSerializeTrackColor() => !_track.IsEmpty;
    private void ResetThumbColor() => ThumbColor = Color.Empty;
    private void ResetTrackColor() => TrackColor = Color.Empty;

    /// <summary>
    /// Largest reachable Value (Maximum - LargeChange + 1), like the Win32 scroll bar.
    /// </summary>
    [Browsable(false)]
    public int MaxValue => Math.Max(_min, _max - _large + 1);

    private void Clamp()
    {
        _value = Math.Clamp(_value, _min, MaxValue);
        Invalidate();
    }

    private bool Vertical => _orientation == Orientation.Vertical;
    private int Length => Vertical ? Height : Width;

    private (float start, float length) ThumbSpan()
    {
        float range = _max - _min + 1;
        float len = Math.Max(S(24f), Length * Math.Min(1f, _large / Math.Max(1f, range)));
        float travel = Length - len;
        float pos = MaxValue == _min ? 0 : travel * (_value - _min) / (MaxValue - _min);
        return (pos, len);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        float h = _alwaysExpanded || _dragging ? 1 : HoverProgress.Value;
        if (h > 0.01f)
        {
            using var b = new SolidBrush(ColorUtil.WithAlpha(_track.Or(t.Track), (int)(90 * h)));
            g.FillRectangle(b, ClientRectangle);
        }

        if (MaxValue <= _min)
        {
            return;
        }

        var (pos, len) = ThumbSpan();
        float thick = (Vertical ? Width : Height);
        float w = thick * (0.3f + 0.4f * h);
        var c = _thumb.Or(ColorUtil.WithAlpha(t.TextMuted, (int)(120 + 80 * h)));
        if (_dragging)
        {
            c = ColorUtil.WithAlpha(c, 255);
        }

        var r = Vertical
            ? new RectangleF((thick - w) / 2, pos + S(2f), w, len - S(4f))
            : new RectangleF(pos + S(2f), (thick - w) / 2, len - S(4f), w);
        Painter.FillShape(g, c, r, w / 2, CornerShape);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || MaxValue <= _min)
        {
            return;
        }

        var (pos, len) = ThumbSpan();
        int p = Vertical ? e.Y : e.X;
        if (p >= pos && p <= pos + len)
        {
            _dragging = true;
            _dragOffset = (int)(p - pos);
        }
        else
        {
            int v = _value + (p < pos ? -_large : _large);
            SetValue(v, p < pos ? ScrollEventType.LargeDecrement : ScrollEventType.LargeIncrement);
        }

        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging)
        {
            return;
        }

        var (_, len) = ThumbSpan();
        float travel = Length - len;
        if (travel <= 0)
        {
            return;
        }

        float p = (Vertical ? e.Y : e.X) - _dragOffset;
        SetValue(_min + (int)Math.Round(p / travel * (MaxValue - _min)), ScrollEventType.ThumbTrack);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_dragging)
        {
            _dragging = false;
            Scroll?.Invoke(this, new ScrollEventArgs(ScrollEventType.EndScroll, _value));
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        SetValue(_value - Math.Sign(e.Delta) * _small * SystemInformation.MouseWheelScrollLines, ScrollEventType.SmallIncrement);
    }

    private void SetValue(int v, ScrollEventType type)
    {
        int old = _value;
        Value = v;
        if (old != _value)
        {
            Scroll?.Invoke(
                this,
                new ScrollEventArgs(type, old, _value, Vertical ? ScrollOrientation.VerticalScroll : ScrollOrientation.HorizontalScroll));
        }
    }
}
