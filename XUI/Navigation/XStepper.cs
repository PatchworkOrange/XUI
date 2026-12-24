using System.ComponentModel;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Navigation;

/// <summary>
/// Step indicator ("1 — 2 — 3"): numbered circles with titles and descriptions, completed checks, error marks, and an
/// animated progress line. Horizontal or vertical; steps can be clickable.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(CurrentStepChanged)), DefaultProperty(nameof(StepsText))]
[Designer("XUI.Design.XSmartTagDesigner, XUI")]
[Design.SmartTag(nameof(StepsText), nameof(CurrentStep), nameof(Orientation), nameof(StepClickMode), nameof(ShowDescriptions))]
[Description("Step indicator with numbered/checked circles, titles, and an animated progress line.")]
public class XStepper : XControl
{
    private readonly List<XStep> _steps = [];
    private string _stepsText = "";
    private int _current;
    private int _indicator = 28;
    private int _lineThickness = 2;
    private int _spacing = 76;
    private Orientation _orientation = Orientation.Horizontal;
    private StepClickMode _clickMode = StepClickMode.VisitedOnly;
    private bool _showDescriptions = true;
    private int _maxVisited;
    private int _hot = -1;
    private readonly AnimatedValue _progress;
    private Color _completedColor;
    private Color _pendingColor;

    public XStepper()
    {
        _progress = CreateAnimation(0);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(560, 76);

    public event EventHandler? CurrentStepChanged;
    public event EventHandler<StepClickEventArgs>? StepClick;

    [Browsable(false)]
    public IReadOnlyList<XStep> Steps => _steps;

    /// <summary>
    /// Designer-friendly steps: one per line, "Title|Description|glyph".
    /// </summary>
    [Category("Data"), DefaultValue(""), Localizable(true)]
    [Editor("System.ComponentModel.Design.MultilineStringEditor, System.Design", "System.Drawing.Design.UITypeEditor, System.Drawing")]
    public string StepsText
    {
        get => _stepsText;
        set
        {
            _stepsText = value ?? "";
            ClearSteps();
            foreach (var line in _stepsText.Split('\n').Select(l => l.TrimEnd('\r')).Where(l => l.Trim().Length > 0))
            {
                var p = line.Split('|');
                AddStep(p[0].Trim(), p.Length > 1 ? p[1].Trim() : "").Glyph = p.Length > 2 ? p[2].Trim() : "";
            }
        }
    }

    public XStep AddStep(string title, string description = "")
    {
        var s = new XStep(title, description) { Owner = this };
        _steps.Add(s);
        CurrentStep = _current;
        Invalidate();
        return s;
    }

    public void ClearSteps()
    {
        foreach (var s in _steps)
        {
            s.Owner = null;
        }

        _steps.Clear();
        _current = 0;
        _maxVisited = 0;
        _progress.Snap(0);
        Invalidate();
    }

    [Category("Behavior"), DefaultValue(0)]
    public int CurrentStep
    {
        get => _current;
        set
        {
            int v = _steps.Count == 0 ? 0 : Math.Clamp(value, 0, _steps.Count - 1);
            _maxVisited = Math.Max(_maxVisited, v);
            if (v == _current && _progress.Target == v)
            {
                return;
            }

            _current = v;
            _progress.AnimateTo(v, IsHandleCreated && !DesignMode ? 320 : 0);
            Invalidate();
            CurrentStepChanged?.Invoke(this, EventArgs.Empty);
        }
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

    [Category("Behavior"), DefaultValue(StepClickMode.VisitedOnly), Description("Which steps the user may click to jump to.")]
    public StepClickMode StepClickMode
    {
        get => _clickMode;
        set => _clickMode = value;
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowDescriptions
    {
        get => _showDescriptions;
        set
        {
            _showDescriptions = value;
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(28)]
    public int IndicatorSize
    {
        get => _indicator;
        set
        {
            _indicator = Math.Clamp(value, 14, 80);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(2)]
    public int LineThickness
    {
        get => _lineThickness;
        set
        {
            _lineThickness = Math.Clamp(value, 1, 10);
            Invalidate();
        }
    }

    [Category("Appearance"), DefaultValue(76), Description("Distance between steps in vertical orientation.")]
    public int VerticalSpacing
    {
        get => _spacing;
        set
        {
            _spacing = Math.Clamp(value, 30, 300);
            Invalidate();
        }
    }

    [Category("Colors"), Description("Completed / active color. Empty = accent.")]
    public Color CompletedColor
    {
        get => _completedColor;
        set
        {
            _completedColor = value;
            Invalidate();
        }
    }

    [Category("Colors")]
    public Color PendingColor
    {
        get => _pendingColor;
        set
        {
            _pendingColor = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeCompletedColor() => !_completedColor.IsEmpty;
    private bool ShouldSerializePendingColor() => !_pendingColor.IsEmpty;
    private void ResetCompletedColor() => CompletedColor = Color.Empty;
    private void ResetPendingColor() => PendingColor = Color.Empty;

    /// <summary>
    /// The furthest step reached so far (VisitedOnly click mode allows up to here).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int MaxVisitedStep
    {
        get => _maxVisited;
        set
        {
            _maxVisited = Math.Clamp(value, 0, Math.Max(0, _steps.Count - 1));
            Invalidate();
        }
    }

    public void Next() => CurrentStep = _current + 1;
    public void Previous() => CurrentStep = _current - 1;

    private bool Vertical => _orientation == Orientation.Vertical;

    private PointF Center(int i)
    {
        float r = S((float)_indicator) / 2;
        if (Vertical)
        {
            return new PointF(S(8f) + r, S(8f) + r + i * S((float)_spacing));
        }

        int n = _steps.Count;
        float pad = Math.Max(r + S(8f), Math.Min(S(70f), Width / (float)Math.Max(1, n) / 2));
        float x = n <= 1 ? Width / 2f : pad + i * (Width - pad * 2) / (n - 1);
        return new PointF(x, S(8f) + r);
    }

    private RectangleF IndicatorRect(int i)
    {
        var c = Center(i);
        float d = S((float)_indicator);
        return new RectangleF(c.X - d / 2, c.Y - d / 2, d, d);
    }

    private Rectangle StepHitRect(int i)
    {
        var ir = IndicatorRect(i);
        if (Vertical)
        {
            return Rectangle.FromLTRB((int)ir.Left, (int)ir.Top, Width, (int)ir.Bottom + S(_showDescriptions ? 22 : 4));
        }

        int n = Math.Max(1, _steps.Count);
        int w = Math.Max((int)ir.Width, Width / n);
        return new Rectangle((int)(ir.Left + ir.Width / 2 - w / 2f), (int)ir.Top, w, Height - (int)ir.Top);
    }

    private StepState Effective(int i)
    {
        var s = _steps[i].State;
        if (s != StepState.Auto)
        {
            return s;
        }

        return i < _current ? StepState.Completed : StepState.Auto;
    }

    private bool CanClick(int i) => _steps[i].State != StepState.Disabled && i != _current && _clickMode switch
    {
        StepClickMode.Any => true,
        StepClickMode.VisitedOnly => i <= _maxVisited,
        _ => false,
    };

    protected override void PaintControl(PaintEventArgs e)
    {
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(BackColor == SystemColors.Control || BackColor.A < 255 ? t.Window : BackColor))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        if (_steps.Count == 0)
        {
            if (DesignMode)
            {
                TextRenderer.DrawText(
                    g,
                    "XStepper: set StepsText",
                    Font,
                    ClientRectangle,
                    t.TextMuted,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }

            return;
        }

        var done = _completedColor.Or(t.Accent);
        var pending = _pendingColor.Or(ColorUtil.WithAlpha(t.Text, 60));
        float p = _progress.Value;
        float th = S((float)_lineThickness);
        float rad = S((float)_indicator) / 2;

        // connectors
        for (int i = 0; i < _steps.Count - 1; i++)
        {
            var a = Center(i);
            var b = Center(i + 1);
            float gap = rad + S(6f);
            var (x1, y1, x2, y2) = Vertical ? (a.X, a.Y + gap, b.X, b.Y - gap) : (a.X + gap, a.Y, b.X - gap, b.Y);
            if (Vertical ? y2 <= y1 : x2 <= x1)
            {
                continue;
            }

            var track = Vertical ? new RectangleF(x1 - th / 2, y1, th, y2 - y1) : new RectangleF(x1, y1 - th / 2, x2 - x1, th);
            Painter.FillShape(g, pending, track, th / 2, CornerShape);
            float f = Math.Clamp(p - i, 0, 1);
            if (f > 0)
            {
                var fill = Vertical ? track with
                {
                    Height = track.Height * f
                } : track with
                {
                    Width = track.Width * f
                };
                Painter.FillShape(g, done, Vertical ? Color.Empty : t.AccentGradientEnd, 0, fill, th / 2, CornerShape);
            }
        }

        using var bold = new Font(Font, FontStyle.Bold);
        using var small = new Font(Font.FontFamily, Font.Size * 0.88f);
        for (int i = 0; i < _steps.Count; i++)
        {
            var s = _steps[i];
            var ir = IndicatorRect(i);
            var st = Effective(i);
            bool active = i == _current;
            bool hot = i == _hot && CanClick(i);
            float grow = active ? Math.Clamp(1 - Math.Abs(p - i), 0, 1) : 0;
            if (active || hot)
            {
                Painter.FillShape(
                    g,
                    ColorUtil.WithAlpha(st == StepState.Error ? t.Danger : done, hot && !active ? 40 : (int)(55 * grow)),
                    RectangleF.Inflate(ir, S(4f), S(4f)),
                    ir.Width / 2 + S(4f),
                    CornerShape);
            }

            switch (st)
            {
                case StepState.Completed:
                    Painter.FillShape(g, done, ir, ir.Width / 2, CornerShape);
                    DrawCheck(g, ir, t.AccentText);
                    break;
                case StepState.Error:
                    Painter.FillShape(g, t.Danger, ir, ir.Width / 2, CornerShape);
                    TextRenderer.DrawText(
                        g,
                        "!",
                        bold,
                        Rectangle.Round(ir),
                        Color.White,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    break;
                default:
                    bool disabled = st == StepState.Disabled;
                    if (active)
                    {
                        Painter.FillShape(g, done, ir, ir.Width / 2, CornerShape);
                    }
                    else
                    {
                        Painter.FillShape(g, t.Window, ir, ir.Width / 2, CornerShape);
                        Painter.DrawShape(
                            g,
                            disabled ? ColorUtil.WithAlpha(t.Text, 40) : pending,
                            S(1.5f),
                            RectangleF.Inflate(ir, -S(0.75f), -S(0.75f)),
                            ir.Width / 2,
                            CornerShape);
                    }

                    var fore = active ? t.AccentText : disabled ? t.TextDisabled : t.TextMuted;
                    if (s.Glyph.Length > 0)
                    {
                        GlyphPainter.Draw(g, s.Glyph, Rectangle.Round(ir), fore, ir.Width * 0.45f);
                    }
                    else
                    {
                        TextRenderer.DrawText(
                            g,
                            (i + 1).ToString(),
                            bold,
                            Rectangle.Round(ir),
                            fore,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                    }

                    break;
            }

            var titleColor = st == StepState.Error
                ? t.Danger
                : st == StepState.Disabled ? t.TextDisabled : active || st == StepState.Completed ? t.Text : t.TextMuted;
            if (Vertical)
            {
                int tx = (int)ir.Right + S(12);
                TextRenderer.DrawText(
                    g,
                    s.Title,
                    active ? bold : Font,
                    new Rectangle(tx, (int)ir.Top, Width - tx - S(4), (int)ir.Height),
                    titleColor,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                if (_showDescriptions && s.Description.Length > 0)
                {
                    TextRenderer.DrawText(
                        g,
                        s.Description,
                        small,
                        new Rectangle(tx, (int)ir.Bottom - S(2), Width - tx - S(4), S(_spacing) - (int)ir.Height - S(6)),
                        t.TextMuted,
                        TextFormatFlags.Left
                            | TextFormatFlags.Top
                            | TextFormatFlags.WordBreak
                            | TextFormatFlags.EndEllipsis
                            | TextFormatFlags.NoPrefix);
                }
            }
            else
            {
                int colW = Math.Max(S(60), Width / _steps.Count - S(8));
                var c = Center(i);
                // centered under the circle, narrowed symmetrically so edge titles stay inside the control
                float half = Math.Max(S(20f), Math.Min(colW / 2f, Math.Min(c.X, Width - c.X)));
                var tr = new Rectangle((int)(c.X - half), (int)ir.Bottom + S(6), (int)(half * 2), Font.Height + S(2));
                const TextFormatFlags align = TextFormatFlags.HorizontalCenter;
                TextRenderer.DrawText(
                    g,
                    s.Title,
                    active ? bold : Font,
                    tr,
                    titleColor,
                    align | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                if (_showDescriptions && s.Description.Length > 0)
                {
                    TextRenderer.DrawText(g, s.Description, small, tr with
                    {
                        Y = tr.Bottom,
                        Height = small.Height + S(2)
                    }, t.TextMuted, align | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine);
                }
            }
        }
    }

    private void DrawCheck(Graphics g, RectangleF r, Color c)
    {
        using var pen = new Pen(c, Math.Max(1.5f, r.Width * 0.09f))
        {
            StartCap = System.Drawing.Drawing2D.LineCap.Round,
            EndCap = System.Drawing.Drawing2D.LineCap.Round,
            LineJoin = System.Drawing.Drawing2D.LineJoin.Round
        };
        g.DrawLines(
            pen,
            [
                new PointF(r.Left + r.Width * 0.3f, r.Top + r.Height * 0.52f),
                new PointF(r.Left + r.Width * 0.45f, r.Top + r.Height * 0.66f),
                new PointF(r.Left + r.Width * 0.71f, r.Top + r.Height * 0.37f)]);
    }

    internal int HitStep(Point p)
    {
        for (int i = 0; i < _steps.Count; i++)
        {
            if (StepHitRect(i).Contains(p))
            {
                return i;
            }
        }

        return -1;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        int h = HitStep(e.Location);
        if (h != _hot)
        {
            _hot = h;
            Cursor = h >= 0 && CanClick(h) ? Cursors.Hand : Cursors.Default;
            Invalidate();
        }
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hot = -1;
        Invalidate();
    }

    protected override void OnMouseClick(MouseEventArgs e)
    {
        base.OnMouseClick(e);
        int h = HitStep(e.Location);
        if (h < 0 || e.Button != MouseButtons.Left || !CanClick(h))
        {
            return;
        }

        var args = new StepClickEventArgs(h);
        StepClick?.Invoke(this, args);
        if (!args.Cancel)
        {
            CurrentStep = h;
        }
    }

    /// <summary>
    /// Height (horizontal) or width-independent height (vertical) that fits all steps.
    /// </summary>
    public int PreferredLength => Vertical
        ? S(16) + Math.Max(0, _steps.Count - 1) * S(_spacing) + S(_indicator) + (_showDescriptions ? S(24) : 0)
        : S(8) + S(_indicator) + S(6) + Font.Height + S(2) + (_showDescriptions ? Font.Height + S(4) : 0) + S(6);
}
