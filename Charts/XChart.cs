using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Globalization;
using XUI.Theming;

namespace XUI.Charts;

public partial class XChart
{
    private ChartAnnotationCollection? _annotationList;
    private Color _rising = Color.Empty;
    private Color _falling = Color.Empty;

    private ChartAnnotationCollection _annotations => _annotationList ??= new ChartAnnotationCollection(this);

    /// <summary>
    /// Reference lines, bands and point labels.
    /// </summary>
    [Category("Data"), DesignerSerializationVisibility(DesignerSerializationVisibility.Content)]
    [Editor("System.ComponentModel.Design.CollectionEditor, System.Design", typeof(System.Drawing.Design.UITypeEditor))]
    public ChartAnnotationCollection Annotations => _annotations;

    /// <summary>
    /// Rising candles and bars. Empty = the palette's blue (blue/orange stays apart for color-blind readers, unlike green/red).
    /// </summary>
    [Category("Appearance")]
    public Color RisingColor
    {
        get => _rising;
        set
        {
            _rising = value;
            Invalidate();
        }
    }

    /// <summary>
    /// Falling candles and bars. Empty = the palette's orange.
    /// </summary>
    [Category("Appearance")]
    public Color FallingColor
    {
        get => _falling;
        set
        {
            _falling = value;
            Invalidate();
        }
    }

    private bool ShouldSerializeRisingColor() => !_rising.IsEmpty;
    private void ResetRisingColor() => RisingColor = Color.Empty;
    private bool ShouldSerializeFallingColor() => !_falling.IsEmpty;
    private void ResetFallingColor() => FallingColor = Color.Empty;

    private Color UpColor => _rising.IsEmpty ? ChartPalette.Series(0, Theme.IsDark) : _rising;
    private Color DownColor => _falling.IsEmpty ? ChartPalette.Series(1, Theme.IsDark) : _falling;

    #region Financial

    private void PaintFinancial(ChartCanvas g, Model m, Color surface)
    {
        if (m.Horizontal)
        {
            return;
        }

        foreach (var s in m.Visible.Where(s => IsFinancial(s.Kind)))
        {
            var pts = s.Points
                .Where(p => p.IsFinancial)
                .Select(p => (P: p, F: Fraction(m, p.Argument)))
                .Where(x => !double.IsNaN(x.F))
                .OrderBy(x => x.F)
                .ToList();
            if (pts.Count == 0)
            {
                continue;
            }

            float gap = float.MaxValue;
            for (int i = 1; i < pts.Count; i++)
            {
                gap = Math.Min(gap, ArgPos(m, pts[i].F) - ArgPos(m, pts[i - 1].F));
            }

            if (gap == float.MaxValue || gap <= 0)
            {
                gap = Continuous(m) ? _plot.Width / 4f : BandSize(m);
            }

            float w = Math.Clamp(gap * 0.64f, 1f, S(28f));
            float lw = Math.Max(1f, S(1.2f));
            using var up = new Pen(UpColor, lw);
            using var down = new Pen(DownColor, lw);
            using var upFill = new SolidBrush(UpColor);
            using var downFill = new SolidBrush(DownColor);
            using var hollow = new SolidBrush(surface);
            var oldMode = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None; // crisp candles
            foreach (var (p, f) in pts)
            {
                float x = ArgPos(m, f);
                if (x < _plot.Left - w || x > _plot.Right + w)
                {
                    continue;
                }

                float yo = ValPos(m, p.Open);
                float yh = ValPos(m, p.High);
                float yl = ValPos(m, p.Low);
                float yc = ValPos(m, p.Close);
                bool rising = p.IsRising;
                var pen = rising ? up : down;
                if (s.Kind == ChartSeriesKind.Ohlc)
                {
                    g.DrawLine(pen, x, yh, x, yl);
                    float tick = Math.Max(S(2f), w / 2);
                    g.DrawLine(pen, x - tick, yo, x, yo);
                    g.DrawLine(pen, x, yc, x + tick, yc);
                    continue;
                }

                float top = Math.Min(yo, yc);
                float bottom = Math.Max(yo, yc);
                g.DrawLine(pen, x, yh, x, top);
                g.DrawLine(pen, x, bottom, x, yl);
                var body = new RectangleF(x - w / 2, top, w, Math.Max(1f, bottom - top));
                if (w < S(3f))
                {
                    g.FillRectangle(rising ? upFill : downFill, body);
                    continue;
                } // too thin to read as hollow

                if (rising)
                {
                    g.FillRectangle(hollow, body);
                    g.DrawRectangle(pen, body.X, body.Y, body.Width, body.Height);
                }
                else
                {
                    g.FillRectangle(downFill, body.X, body.Y, body.Width + 0.5f, body.Height);
                }
            }

            g.SmoothingMode = oldMode;
        }
    }

    #endregion

    #region Annotations

    /// <summary>
    /// An annotation argument's position as a domain fraction (NaN when it doesn't fit the axis).
    /// </summary>
    private double AnnotationFraction(Model m, object? a)
    {
        if (a == null)
        {
            return double.NaN;
        }

        if (Continuous(m))
        {
            try
            {
                if (m.Arg == ArgKind.Date
                    && a is string sd
                    && DateTime.TryParse(sd, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                {
                    a = d;
                }

                if (m.Arg == ArgKind.Date && a is not DateTime)
                {
                    return double.NaN;
                }

                return (ToNumber(a) - m.DMin) / (m.DMax - m.DMin);
            }
            catch (Exception ex) when (ex is FormatException or InvalidCastException)
            {
                return double.NaN;
            }
        }

        if (m.CategoryIndex.TryGetValue(a, out var i))
        {
            return CategoryFraction(m, i);
        }

        var text = Convert.ToString(a, CultureInfo.InvariantCulture);
        for (int k = 0; k < m.Categories.Count; k++)
        {
            if (Convert.ToString(m.Categories[k], CultureInfo.InvariantCulture) == text)
            {
                return CategoryFraction(m, k);
            }
        }

        return double.NaN;
    }

    private Color AnnotationInk(ChartAnnotation a, XTheme t) => a.Color.IsEmpty
        ? ColorUtil.Blend(ChartPalette.Surface(t), t.Text, 0.62f)
        : a.Color;

    private void PaintAnnotationBands(ChartCanvas g, XTheme t, Model m)
    {
        foreach (var a in _annotations)
        {
            if (a.Kind is not (ChartAnnotationKind.ValueBand or ChartAnnotationKind.ArgumentBand))
            {
                continue;
            }

            var tint = a.Color.IsEmpty ? ColorUtil.WithAlpha(t.Text, t.IsDark ? 26 : 16) : ColorUtil.WithAlpha(a.Color, t.IsDark ? 52 : 40);
            RectangleF r;
            if (a.Kind == ChartAnnotationKind.ValueBand)
            {
                if (double.IsNaN(a.Value) || double.IsNaN(a.Value2))
                {
                    continue;
                }

                float p1 = ValPos(m, a.Value);
                float p2 = ValPos(m, a.Value2);
                r = m.Horizontal
                    ? RectangleF.FromLTRB(Math.Min(p1, p2), _plot.Top, Math.Max(p1, p2), _plot.Bottom)
                    : RectangleF.FromLTRB(_plot.Left, Math.Min(p1, p2), _plot.Right, Math.Max(p1, p2));
            }
            else
            {
                double f1 = AnnotationFraction(m, a.Argument);
                double f2 = AnnotationFraction(m, a.Argument2 ?? a.Argument);
                if (double.IsNaN(f1) || double.IsNaN(f2))
                {
                    continue;
                }

                float half = Continuous(m) ? 0 : BandSize(m) / 2; // categories: cover whole bands
                float p1 = ArgPos(m, Math.Min(f1, f2)) - half;
                float p2 = ArgPos(m, Math.Max(f1, f2)) + half;
                r = m.Horizontal
                    ? RectangleF.FromLTRB(_plot.Left, p1, _plot.Right, p2)
                    : RectangleF.FromLTRB(p1, _plot.Top, p2, _plot.Bottom);
            }

            r.Intersect(_plot);
            if (r.Width <= 0 || r.Height <= 0)
            {
                continue;
            }

            using (var b = new SolidBrush(tint))
            {
                g.FillRectangle(b, r);
            }

            if (a.Text.Length > 0)
            {
                g.DrawText(
                    a.Text,
                    Font,
                    Rectangle.Round(new RectangleF(r.Left + S(4), r.Top + S(3), Math.Max(S(40), r.Width - S(8)), Font.Height + S(2))),
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding);
            }
        }
    }

    private void PaintAnnotationLines(ChartCanvas g, XTheme t, Model m, Color surface)
    {
        foreach (var a in _annotations)
        {
            if (a.Kind is ChartAnnotationKind.ValueBand or ChartAnnotationKind.ArgumentBand)
            {
                continue;
            }

            var ink = AnnotationInk(a, t);
            using var pen = new Pen(ink, Math.Max(1f, S(1.25f))) { DashStyle = a.Dashed ? DashStyle.Dash : DashStyle.Solid };
            switch (a.Kind)
            {
                case ChartAnnotationKind.ValueLine:
                    {
                        if (double.IsNaN(a.Value))
                        {
                            break;
                        }

                        float p = ValPos(m, a.Value);
                        if (m.Horizontal)
                        {
                            if (p < _plot.Left || p > _plot.Right)
                            {
                                break;
                            }

                            g.DrawLine(pen, p, _plot.Top, p, _plot.Bottom);
                            if (a.Text.Length > 0)
                            {
                                Halo(g, t, a.Text, new Point((int)p + S(4), _plot.Top + S(2)), surface);
                            }
                        }
                        else
                        {
                            if (p < _plot.Top || p > _plot.Bottom)
                            {
                                break;
                            }

                            g.DrawLine(pen, _plot.Left, p, _plot.Right, p);
                            if (a.Text.Length > 0)
                            {
                                var sz = g.MeasureText(a.Text, Font, Size.Empty, TextFormatFlags.NoPadding);
                                int ty = p - sz.Height - S(3) < _plot.Top ? (int)p + S(3) : (int)p - sz.Height - S(3);
                                Halo(g, t, a.Text, new Point(_plot.Right - sz.Width - S(4), ty), surface);
                            }
                        }

                        break;
                    }

                case ChartAnnotationKind.ArgumentLine:
                    {
                        double f = AnnotationFraction(m, a.Argument);
                        if (double.IsNaN(f) || !InView(f))
                        {
                            break;
                        }

                        float p = ArgPos(m, f);
                        if (m.Horizontal)
                        {
                            g.DrawLine(pen, _plot.Left, p, _plot.Right, p);
                            if (a.Text.Length > 0)
                            {
                                Halo(
                                    g,
                                    t,
                                    a.Text,
                                    new Point(
                                        _plot.Right - g.MeasureText(a.Text, Font, Size.Empty, TextFormatFlags.NoPadding).Width - S(4),
                                        (int)p - Font.Height - S(2)),
                                    surface);
                            }
                        }
                        else
                        {
                            g.DrawLine(pen, p, _plot.Top, p, _plot.Bottom);
                            if (a.Text.Length > 0)
                            {
                                var sz = g.MeasureText(a.Text, Font, Size.Empty, TextFormatFlags.NoPadding);
                                int tx = p + S(4) + sz.Width > _plot.Right ? (int)p - S(4) - sz.Width : (int)p + S(4);
                                Halo(g, t, a.Text, new Point(tx, _plot.Top + S(2)), surface);
                            }
                        }

                        break;
                    }

                case ChartAnnotationKind.Label:
                    {
                        double f = AnnotationFraction(m, a.Argument);
                        if (double.IsNaN(f) || double.IsNaN(a.Value) || !InView(f))
                        {
                            break;
                        }

                        var at = m.Horizontal ? new PointF(ValPos(m, a.Value), ArgPos(m, f)) : new PointF(ArgPos(m, f), ValPos(m, a.Value));
                        if (!RectangleF.Inflate(_plot, 1, 1).Contains(at))
                        {
                            break;
                        }

                        var marker = a.Color.IsEmpty ? t.Text : a.Color;
                        if (a.Text.Length > 0)
                        {
                            var sz = g.MeasureText(a.Text, Font, Size.Empty, TextFormatFlags.NoPadding);
                            // the callout goes up and right, or wherever it fits inside the plot
                            float dx = at.X + S(14) + sz.Width > _plot.Right ? -S(14) - sz.Width : S(14);
                            float dy = at.Y - S(26) - sz.Height < _plot.Top ? S(18) : -S(26);
                            var box = new Point((int)(at.X + dx), (int)(at.Y + dy));
                            using var leader = new Pen(ColorUtil.WithAlpha(t.Text, 140), 1f);
                            var end = new PointF(dx > 0 ? box.X - S(2) : box.X + sz.Width + S(2), box.Y + sz.Height / 2f);
                            g.DrawLine(leader, at, end);
                            Halo(g, t, a.Text, box, surface);
                        }

                        Dot(g, at, marker, surface);
                        break;
                    }
            }
        }
    }

    /// <summary>
    /// Annotation text on a small surface-colored backing so it reads over gridlines and data.
    /// </summary>
    private void Halo(ChartCanvas g, XTheme t, string text, Point at, Color surface)
    {
        var sz = g.MeasureText(text, Font, Size.Empty, TextFormatFlags.NoPadding);
        g.FillRound(ColorUtil.WithAlpha(surface, 225), new RectangleF(at.X - S(3), at.Y - S(1), sz.Width + S(6), sz.Height + S(2)), S(3f));
        g.DrawText(text, Font, at, t.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
    }

    #endregion
}
