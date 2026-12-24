using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Themed slider.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(ValueChanged)), DefaultProperty(nameof(Value))]
[Designer("XUI.Design.XTrackBarDesigner, XUI")]
[Description("Themed slider with ticks, value tooltip and keyboard support.")]
public class XTrackBar : XControl
{
    private int _min;
    private int _max = 100;
    private int _value;
    private int _small = 1;
    private int _large = 10;
    private int _tickFreq = 10;
    private int _trackThickness = 4;
    private int _thumbSize = 18;
    private Orientation _orientation = Orientation.Horizontal;
    private bool _showTicks;
    private bool _dragging;
    private bool _showValueTip = true;
    private Color _track;
    private Color _fill;
    private Color _tick;
    private readonly StateColors _thumb;
    private XToolTip? _tip;

    public XTrackBar()
    {
        _thumb = NewColors();
        Cursor = Cursors.Hand;
    }

    protected override Size DefaultSize => new(220, 32);

    public event EventHandler? ValueChanged;
    public event ScrollEventHandler? Scroll;

    [Category("Behavior"), DefaultValue(0)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Minimum
    {
        get => _min;
        set
        {
            _min = value;
            if (_max < _min)
            {
                _max = _min;
            }

            Value = _value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(100)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Maximum
    {
        get => _max;
        set
        {
            _max = Math.Max(value, _min);
            Value = _value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(1)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int SmallChange
    {
        get => _small;
        set => _small = Math.Max(1, value);
    }

    [Category("Behavior"), DefaultValue(10)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int LargeChange
    {
        get => _large;
        set => _large = Math.Max(1, value);
    }

    [Category("Behavior"), DefaultValue(0), Bindable(true)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int Value
    {
        get => _value;
        set
        {
            int v = Math.Clamp(value, _min, _max);
            if (v == _value)
            {
                return;
            }

            _value = v;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    [Category("Appearance"), DefaultValue(Orientation.Horizontal)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public Orientation Orientation
    {
        get => _orientation;
        set
        {
            _orientation = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool ShowTicks
    {
        get => _showTicks;
        set
        {
            _showTicks = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(10)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int TickFrequency
    {
        get => _tickFreq;
        set
        {
            _tickFreq = Math.Max(1, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(4)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int TrackThickness
    {
        get => _trackThickness;
        set
        {
            _trackThickness = Math.Clamp(value, 1, 40);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(18)]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public int ThumbSize
    {
        get => _thumbSize;
        set
        {
            _thumbSize = Math.Clamp(value, 6, 60);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Shows the value in a tooltip while dragging.")]
    [Browsable(true), DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
    public bool ShowValueToolTip
    {
        get => _showValueTip;
        set => _showValueTip = value;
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
    public Color TickColor
    {
        get => _tick;
        set
        {
            _tick = value;
            Invalidate();
        }
    }

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public StateColors ThumbColors => _thumb;

    private bool ShouldSerializeTrackColor() => !_track.IsEmpty;
    private bool ShouldSerializeFillColor() => !_fill.IsEmpty;
    private bool ShouldSerializeTickColor() => !_tick.IsEmpty;
    private bool ShouldSerializeThumbColors() => _thumb.IsCustomized;
    private void ResetTrackColor() => TrackColor = Color.Empty;
    private void ResetFillColor() => FillColor = Color.Empty;
    private void ResetTickColor() => TickColor = Color.Empty;
    private void ResetThumbColors() => _thumb.Reset();

    private bool Vertical => _orientation == Orientation.Vertical;
    private float Fraction => _max == _min ? 0 : (float)(_value - _min) / (_max - _min);

    private (float start, float end) TrackSpan()
    {
        float half = S((float)_thumbSize) / 2 + 1;
        return Vertical ? (Height - half, half) : (half, Width - half);
    }

    private PointF ThumbCenter()
    {
        var (a, b) = TrackSpan();
        float p = a + (b - a) * Fraction;
        return Vertical ? new PointF(Width / 2f, p) : new PointF(p, Height / 2f);
    }

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var (a, b) = TrackSpan();
        float th = S((float)_trackThickness);
        var c = ThumbCenter();
        var trackColor = _track.Or(t.Track);
        var fill = Enabled ? _fill.Or(t.Accent) : t.TextDisabled;

        RectangleF full;
        RectangleF filled;
        if (Vertical)
        {
            full = new RectangleF(c.X - th / 2, b, th, a - b);
            filled = new RectangleF(c.X - th / 2, c.Y, th, a - c.Y);
        }
        else
        {
            full = new RectangleF(a, c.Y - th / 2, b - a, th);
            filled = new RectangleF(a, c.Y - th / 2, c.X - a, th);
        }

        Painter.FillShape(g, trackColor, full, th / 2, CornerShape);
        Painter.FillShape(g, fill, filled, th / 2, CornerShape);

        if (_showTicks && _max > _min)
        {
            using var tp = new Pen(_tick.Or(t.TextMuted));
            for (int v = _min; v <= _max; v += _tickFreq)
            {
                float f = (float)(v - _min) / (_max - _min);
                float p = a + (b - a) * f;
                if (Vertical)
                {
                    g.DrawLine(tp, c.X + S(12f), p, c.X + S(16f), p);
                }
                else
                {
                    g.DrawLine(tp, p, c.Y + S(12f), p, c.Y + S(16f));
                }
            }
        }

        float h = HoverProgress.Value;
        float ts = S((float)_thumbSize);
        var thumbFill = _thumb.Get(State, t.Surface, t.Surface, t.Surface, t.SurfaceAlt);
        var tr = new RectangleF(c.X - ts / 2, c.Y - ts / 2, ts, ts);
        Painter.FillShape(g, thumbFill, tr, ts / 2, CornerShape);
        Painter.DrawShape(g, t.Border, S(1f), tr, ts / 2, CornerShape);
        float inner = ts * (0.45f + 0.12f * h - (IsPressed ? 0.1f : 0));
        Painter.FillShape(g, fill, new RectangleF(c.X - inner / 2, c.Y - inner / 2, inner, inner), inner / 2, CornerShape);
    }

    private void SetFromPoint(Point p)
    {
        var (a, b) = TrackSpan();
        float pos = Vertical ? p.Y : p.X;
        float f = Math.Clamp((pos - a) / (b - a), 0, 1);
        Value = _min + (int)Math.Round(f * (_max - _min));
        Scroll?.Invoke(this, new ScrollEventArgs(ScrollEventType.ThumbTrack, _value));
        if (_showValueTip && _dragging)
        {
            _tip ??= new XToolTip();
            var c = ThumbCenter();
            _tip.ShowAt(_value.ToString(), this, new Point((int)c.X - S(8), (int)c.Y - S(40)), 1500);
        }
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        Focus();
        _dragging = true;
        SetFromPoint(e.Location);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_dragging)
        {
            SetFromPoint(e.Location);
        }
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _dragging = false;
        _tip?.Hide(this);
        Scroll?.Invoke(this, new ScrollEventArgs(ScrollEventType.EndScroll, _value));
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Value += Math.Sign(e.Delta) * _small;
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Left or Keys.Down:
                Value -= _small;
                break;
            case Keys.Right or Keys.Up:
                Value += _small;
                break;
            case Keys.PageDown:
                Value -= _large;
                break;
            case Keys.PageUp:
                Value += _large;
                break;
            case Keys.Home:
                Value = _min;
                break;
            case Keys.End:
                Value = _max;
                break;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tip?.Dispose();
        }

        base.Dispose(disposing);
    }
}
