using System.ComponentModel;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Controls;

/// <summary>
/// Two-thumb slider for picking a range (price from–to, date span, zoom window). Drag either thumb, or drag the
/// filled section to move the whole range. Keyboard: arrows move the active thumb, Tab switches thumbs.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(RangeChanged)), DefaultProperty(nameof(LowerValue))]
[Designer(typeof(XUI.Design.XSmartTagDesigner))]
[Design.SmartTag(nameof(Minimum), nameof(Maximum), nameof(LowerValue), nameof(UpperValue), nameof(MinimumRange), nameof(ShowTicks), nameof(ShowLabels), nameof(Orientation))]
[Description("Range slider with two thumbs, draggable range, ticks and labels.")]
public partial class XRangeTrackBar : XControl
{
    private int _min;
    private int _max = 100;
    private int _lower = 25;
    private int _upper = 75;
    private int _small = 1;
    private int _large = 10;
    private int _tickFreq = 10;
    private int _minRange;
    private int _trackThickness = 4;
    private int _thumbSize = 18;
    private Orientation _orientation = Orientation.Horizontal;
    private bool _showTicks;
    private bool _showLabels;
    private bool _showTip = true;
    private string _labelFormat = "{0}";
    private Color _track;
    private Color _fill;
    private Color _tick;
    private Color _labelColor;
    private readonly StateColors _thumb;
    private Part _drag;
    private Part _hot;
    private Part _active = Part.Lower;
    private int _dragOffset;
    private int _dragLower;
    private int _dragUpper;
    private XToolTip? _tip;

    public XRangeTrackBar()
    {
        _thumb = NewColors();
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.Selectable, true);
    }

    protected override Size DefaultSize => new(260, 36);

    public event EventHandler? RangeChanged;
    public event ScrollEventHandler? Scroll;

    #region Properties

    [Category("Behavior"), DefaultValue(0)]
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

            SetRange(_lower, _upper);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(100)]
    public int Maximum
    {
        get => _max;
        set
        {
            _max = Math.Max(value, _min);
            SetRange(_lower, _upper);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(1)]
    public int SmallChange
    {
        get => _small;
        set => _small = Math.Max(1, value);
    }

    [Category("Behavior"), DefaultValue(10)]
    public int LargeChange
    {
        get => _large;
        set => _large = Math.Max(1, value);
    }

    [Category("Behavior"), DefaultValue(0), Description("Smallest allowed gap between the thumbs.")]
    public int MinimumRange
    {
        get => _minRange;
        set
        {
            _minRange = Math.Max(0, value);
            SetRange(_lower, _upper);
        }
    }

    [Category("Behavior"), DefaultValue(25), Bindable(true)]
    public int LowerValue
    {
        get => _lower;
        set => SetRange(value, Math.Max(_upper, value + _minRange), keepUpper: false);
    }

    [Category("Behavior"), DefaultValue(75), Bindable(true)]
    public int UpperValue
    {
        get => _upper;
        set => SetRange(Math.Min(_lower, value - _minRange), value, keepUpper: true);
    }

    /// <summary>
    /// Sets both ends at once (one RangeChanged).
    /// </summary>
    public void SetRange(int lower, int upper) => SetRange(lower, upper, keepUpper: false);

    private void SetRange(int lower, int upper, bool keepUpper)
    {
        int gap = Math.Min(_minRange, _max - _min);
        if (keepUpper)
        {
            upper = Math.Clamp(upper, _min + gap, _max);
            lower = Math.Clamp(lower, _min, upper - gap);
        }
        else
        {
            lower = Math.Clamp(lower, _min, _max - gap);
            upper = Math.Clamp(upper, lower + gap, _max);
        }

        if (lower == _lower && upper == _upper)
        {
            return;
        }

        _lower = lower;
        _upper = upper;
        Invalidate();
        RangeChanged?.Invoke(this, EventArgs.Empty);
    }

    [Category("Appearance"), DefaultValue(Orientation.Horizontal)]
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
    public int TickFrequency
    {
        get => _tickFreq;
        set
        {
            _tickFreq = Math.Max(1, value);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(false), Description("Shows the two values beside the thumbs.")]
    public bool ShowLabels
    {
        get => _showLabels;
        set
        {
            _showLabels = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue("{0}"), Description("Label / tooltip format; {0} = value, e.g. \"${0:N0}\".")]
    public string LabelFormat
    {
        get => _labelFormat;
        set
        {
            _labelFormat = value ?? "{0}";
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(4)]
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
    public int ThumbSize
    {
        get => _thumbSize;
        set
        {
            _thumbSize = Math.Clamp(value, 6, 60);
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(true)]
    public bool ShowValueToolTip
    {
        get => _showTip;
        set => _showTip = value;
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

    [Category("Colors")]
    public Color LabelColor
    {
        get => _labelColor;
        set
        {
            _labelColor = value;
            Invalidate();
        }
    }

    [Category("Colors"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    public StateColors ThumbColors => _thumb;

    private bool ShouldSerializeTrackColor() => !_track.IsEmpty;
    private bool ShouldSerializeFillColor() => !_fill.IsEmpty;
    private bool ShouldSerializeTickColor() => !_tick.IsEmpty;
    private bool ShouldSerializeLabelColor() => !_labelColor.IsEmpty;
    private bool ShouldSerializeThumbColors() => _thumb.IsCustomized;
    private void ResetTrackColor() => TrackColor = Color.Empty;
    private void ResetFillColor() => FillColor = Color.Empty;
    private void ResetTickColor() => TickColor = Color.Empty;
    private void ResetLabelColor() => LabelColor = Color.Empty;
    private void ResetThumbColors() => _thumb.Reset();

    #endregion

    #region Geometry

    private bool Vertical => _orientation == Orientation.Vertical;

    private string Format(int v)
    {
        try
        {
            return string.Format(_labelFormat, v);
        }
        catch (FormatException)
        {
            return v.ToString();
        }
    }

    /// <summary>
    /// Pixel span of the track along the main axis (start = Minimum).
    /// </summary>
    private (float start, float end) Span()
    {
        float half = S((float)_thumbSize) / 2 + 1;
        return Vertical ? (Height - half, half) : (half, Width - half);
    }

    /// <summary>
    /// Cross-axis center of the track (shifted up when labels sit below).
    /// </summary>
    private float Cross => Vertical
        ? (_showLabels ? S(14f) + S((float)_thumbSize) / 2 : Width / 2f)
        : (_showLabels ? S((float)_thumbSize) / 2 + S(4f) : Height / 2f);

    private float Pos(int v)
    {
        var (a, b) = Span();
        return _max == _min ? a : a + (b - a) * (v - _min) / (float)(_max - _min);
    }

    private PointF Center(int v) => Vertical ? new PointF(Cross, Pos(v)) : new PointF(Pos(v), Cross);

    private int ValueAt(Point p)
    {
        var (a, b) = Span();
        float pos = Vertical ? p.Y : p.X;
        float f = Math.Clamp((pos - a) / (b - a), 0, 1);
        return _min + (int)Math.Round(f * (_max - _min));
    }

    private RectangleF ThumbRect(int v)
    {
        var c = Center(v);
        float ts = S((float)_thumbSize);
        return new RectangleF(c.X - ts / 2, c.Y - ts / 2, ts, ts);
    }

    private Part HitTest(Point p)
    {
        var lr = ThumbRect(_lower);
        var ur = ThumbRect(_upper);
        bool inL = RectangleF.Inflate(lr, 2, 2).Contains(p);
        bool inU = RectangleF.Inflate(ur, 2, 2).Contains(p);
        if (inL && inU)
        {
            return _active == Part.Upper || ValueAt(p) > _upper ? Part.Upper : Part.Lower; // stacked thumbs
        }

        if (inU)
        {
            return Part.Upper;
        }

        if (inL)
        {
            return Part.Lower;
        }

        float main = Vertical ? p.Y : p.X;
        float cross = Vertical ? p.X : p.Y;
        float lo = Math.Min(Pos(_lower), Pos(_upper));
        float hi = Math.Max(Pos(_lower), Pos(_upper));
        if (main > lo && main < hi && Math.Abs(cross - Cross) <= S((float)_thumbSize) / 2)
        {
            return Part.Range;
        }

        return Part.None;
    }

    #endregion

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        var (a, b) = Span();
        float th = S((float)_trackThickness);
        float cross = Cross;
        var fill = Enabled ? _fill.Or(t.Accent) : t.TextDisabled;
        float pl = Pos(_lower);
        float pu = Pos(_upper);

        RectangleF full = Vertical ? new RectangleF(cross - th / 2, b, th, a - b) : new RectangleF(a, cross - th / 2, b - a, th);
        RectangleF filled = Vertical ? new RectangleF(cross - th / 2, pu, th, pl - pu) : new RectangleF(pl, cross - th / 2, pu - pl, th);
        Painter.FillShape(g, _track.Or(t.Track), full, th / 2, CornerShape);
        bool rangeHot = (_hot == Part.Range || _drag == Part.Range) && Enabled;
        if (filled.Width > 0 && filled.Height > 0)
        {
            var rr = Vertical ? filled : RectangleF.Inflate(filled, 0, rangeHot ? S(1f) : 0);
            Painter.FillShape(g, rangeHot ? ColorUtil.Lighten(fill, 0.12f) : fill, rr, th / 2, CornerShape);
        }

        if (_showTicks && _max > _min)
        {
            using var tp = new Pen(_tick.Or(t.TextMuted));
            float o = S((float)_thumbSize) / 2 + S(3f);
            for (int v = _min; v <= _max; v += _tickFreq)
            {
                float p = Pos(v);
                if (Vertical)
                {
                    g.DrawLine(tp, cross + o, p, cross + o + S(4f), p);
                }
                else
                {
                    g.DrawLine(tp, p, cross + o, p, cross + o + S(4f));
                }
            }
        }

        foreach (var (part, v) in new[] { (Part.Lower, _lower), (Part.Upper, _upper) })
        {
            var tr = ThumbRect(v);
            var st = !Enabled
                ? VisualState.Disabled
                : _drag == part ? VisualState.Pressed : _hot == part ? VisualState.Hover : VisualState.Normal;
            Painter.FillShape(g, _thumb.Get(st, t.Surface, t.Surface, t.Surface, t.SurfaceAlt), tr, tr.Width / 2, CornerShape);
            Painter.DrawShape(g, Focused && _active == part ? t.Accent : t.Border, Painter.BorderPixel, tr, tr.Width / 2, CornerShape);
            float inner = tr.Width * (st == VisualState.Hover ? 0.55f : st == VisualState.Pressed ? 0.38f : 0.45f);
            var c = Center(v);
            Painter.FillShape(g, fill, new RectangleF(c.X - inner / 2, c.Y - inner / 2, inner, inner), inner / 2, CornerShape);
        }

        if (_showLabels)
        {
            var color = _labelColor.Or(t.TextMuted);
            float o = S((float)_thumbSize) / 2 + S(_showTicks ? 9f : 3f);
            foreach (var v in new[] { _lower, _upper })
            {
                var text = Format(v);
                var sz = TextRenderer.MeasureText(g, text, Font, Size.Empty, TextFormatFlags.NoPadding);
                var c = Center(v);
                var r = Vertical
                    ? new Rectangle((int)(cross + o), (int)(c.Y - sz.Height / 2f), sz.Width, sz.Height)
                    : new Rectangle((int)Math.Clamp(c.X - sz.Width / 2f, 0, Width - sz.Width), (int)(cross + o), sz.Width, sz.Height);
                TextRenderer.DrawText(g, text, Font, r, color, TextFormatFlags.NoPadding);
            }
        }
    }

    #region Input

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left || !Enabled)
        {
            return;
        }

        Focus();
        var part = HitTest(e.Location);
        if (part == Part.None)
        {
            // click on the track: jump the nearer thumb there
            int v = ValueAt(e.Location);
            part = Math.Abs(v - _lower) <= Math.Abs(v - _upper) && !(v > _upper) ? Part.Lower : Part.Upper;
            if (part == Part.Lower)
            {
                LowerValue = v;
            }
            else
            {
                UpperValue = v;
            }
        }

        _drag = part;
        if (part != Part.Range)
        {
            _active = part;
        }

        _dragOffset = ValueAt(e.Location);
        _dragLower = _lower;
        _dragUpper = _upper;
        Capture = true;
        Invalidate();
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (_drag == Part.None)
        {
            var h = HitTest(e.Location);
            if (h != _hot)
            {
                _hot = h;
                Cursor = h == Part.Range ? (Vertical ? Cursors.SizeNS : Cursors.SizeWE) : Cursors.Hand;
                Invalidate();
            }

            return;
        }

        int v = ValueAt(e.Location);
        switch (_drag)
        {
            case Part.Lower:
                LowerValue = Math.Min(v, _upper - _minRange);
                ShowTip(_lower);
                break;
            case Part.Upper:
                UpperValue = Math.Max(v, _lower + _minRange);
                ShowTip(_upper);
                break;
            case Part.Range:
                int d = v - _dragOffset;
                int width = _dragUpper - _dragLower;
                int lo = Math.Clamp(_dragLower + d, _min, _max - width);
                SetRange(lo, lo + width);
                ShowTip(-1);
                break;
        }

        Scroll?.Invoke(this, new ScrollEventArgs(ScrollEventType.ThumbTrack, _drag == Part.Upper ? _upper : _lower));
    }

    private void ShowTip(int v)
    {
        if (!_showTip || _showLabels)
        {
            return;
        }

        _tip ??= new XToolTip();
        var c = v < 0 ? Center(_lower + (_upper - _lower) / 2) : Center(v);
        _tip.ShowAt(v < 0 ? $"{Format(_lower)} – {Format(_upper)}" : Format(v), this, new Point((int)c.X - S(10), (int)c.Y - S(42)), 1500);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_drag == Part.None)
        {
            return;
        }

        _drag = Part.None;
        Capture = false;
        _tip?.Hide(this);
        Scroll?.Invoke(this, new ScrollEventArgs(ScrollEventType.EndScroll, _lower));
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if (_hot != Part.None)
        {
            _hot = Part.None;
            Invalidate();
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Nudge(Math.Sign(e.Delta) * _small);
    }

    private void Nudge(int d)
    {
        if (_active == Part.Upper)
        {
            UpperValue = Math.Max(_upper + d, _lower + _minRange);
        }
        else
        {
            LowerValue = Math.Min(_lower + d, _upper - _minRange);
        }
    }

    protected override bool IsInputKey(Keys keyData) =>
        keyData is Keys.Left or Keys.Right or Keys.Up or Keys.Down
            || (keyData is Keys.Tab or (Keys.Shift | Keys.Tab) && TabSwitches(keyData))
            || base.IsInputKey(keyData);

    private bool TabSwitches(Keys k) => (k & Keys.Shift) == 0 ? _active == Part.Lower : _active == Part.Upper;

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Tab:
                _active = e.Shift ? Part.Lower : Part.Upper;
                Invalidate();
                break;
            case Keys.Left:
                Nudge(-_small);
                break;
            case Keys.Right:
                Nudge(_small);
                break;
            case Keys.Up:
                Nudge(_small);
                break;
            case Keys.Down:
                Nudge(-_small);
                break;
            case Keys.PageUp:
                Nudge(_large);
                break;
            case Keys.PageDown:
                Nudge(-_large);
                break;
            case Keys.Home:
                if (_active == Part.Upper)
                {
                    UpperValue = _lower + _minRange;
                }
                else
                {
                    LowerValue = _min;
                }

                break;
            case Keys.End:
                if (_active == Part.Lower)
                {
                    LowerValue = _upper - _minRange;
                }
                else
                {
                    UpperValue = _max;
                }

                break;
        }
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

    #endregion

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _tip?.Dispose();
        }

        base.Dispose(disposing);
    }
}
