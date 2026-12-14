using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Scheduling;

public partial class XScheduler
{
    #region Year view

    private readonly List<(DateTime Month, Rectangle Bounds)> _yearMonths = [];

    private readonly Dictionary<DateTime, int> _yearCounts = [];
    private int _yearMax;
    private DateTime? _yearHot;
    private int _yearCell;
    private Font? _yearFont;
    private Font? _yearBold;

    /// <summary>
    /// Appointments (occurrences) touching each day of the shown year, as the year view shades them.
    /// </summary>
    public int GetDayLoad(DateTime day)
    {
        EnsureLayout();
        return _yearCounts.GetValueOrDefault(day.Date);
    }

    private void LayoutYear()
    {
        _yearMonths.Clear();
        _yearCounts.Clear();
        _yearMax = 0;
        var cr = ContentRect;
        var first = new DateTime(_date.Year, 1, 1);
        foreach (var o in GetOccurrences(first, first.AddYears(1)))
        {
            foreach (var d in DaysOf(o))
            {
                if (d.Year == _date.Year)
                {
                    _yearMax = Math.Max(_yearMax, _yearCounts[d] = _yearCounts.GetValueOrDefault(d) + 1);
                }
            }
        }

        // the grid of months (6×2, 4×3, 3×4 or 2×6) that gives the biggest day cells
        int pad = S(12);
        int cols = 3;
        int rows = 4;
        float best = -1;
        foreach (int c in new[] { 6, 4, 3, 2 })
        {
            int r = 12 / c;
            float bw = (cr.Width - pad * (c + 1)) / (float)c;
            float bh = (cr.Height - pad * (r + 1)) / (float)r;
            float cell = Math.Min(bw / 7f, (bh - S(8)) / 8f); // 6 weeks + month name + weekday initials
            if (cell > best)
            {
                best = cell;
                cols = c;
                rows = r;
            }
        }

        int cw = (cr.Width - pad * (cols + 1)) / cols;
        int ch = (cr.Height - pad * (rows + 1)) / rows;
        _yearCell = Math.Max(S(10), (int)best);
        _yearFont?.Dispose();
        _yearBold?.Dispose();
        float px = Math.Clamp(_yearCell * 0.55f, S(7f), Font.Height * 0.85f);
        _yearFont = new Font(Font.FontFamily, px, FontStyle.Regular, GraphicsUnit.Pixel);
        _yearBold = new Font(Font.FontFamily, px, FontStyle.Bold, GraphicsUnit.Pixel);
        for (int i = 0; i < 12; i++)
        {
            _yearMonths.Add((first.AddMonths(i), new Rectangle(
                cr.Left + pad + i % cols * (cw + pad),
                cr.Top + pad + i / cols * (ch + pad),
                cw,
                ch)));
        }
    }

    /// <summary>
    /// Each day cell of a month block: 7 columns × 6 rows under the month name and weekday initials.
    /// </summary>
    private IEnumerable<(DateTime Day, Rectangle Cell)> YearCells(DateTime month, Rectangle r)
    {
        int head = Font.Height + S(6);
        int dow = _yearCell;
        int cw = r.Width / 7;
        int ch = Math.Max(S(8), Math.Min(_yearCell, (r.Height - head - dow) / 6));
        var start = WeekStartOf(month);
        for (int i = 0; i < 42; i++)
        {
            var d = start.AddDays(i);
            if (d.Month != month.Month)
            {
                continue;
            }

            yield return (d, new Rectangle(r.Left + i % 7 * cw, r.Top + head + dow + i / 7 * ch, cw, ch));
        }
    }

    private DateTime? YearDayAt(Point p)
    {
        foreach (var (m, r) in _yearMonths)
        {
            if (!r.Contains(p))
            {
                continue;
            }

            foreach (var (d, c) in YearCells(m, r))
            {
                if (c.Contains(p))
                {
                    return d;
                }
            }
        }

        return null;
    }

    private DateTime? YearMonthAt(Point p)
    {
        int head = Font.Height + S(6);
        foreach (var (m, r) in _yearMonths)
        {
            if (new Rectangle(r.Left, r.Top, r.Width, head).Contains(p))
            {
                return m;
            }
        }

        return null;
    }

    private void PaintYear(Graphics g, XTheme t)
    {
        var ci = CultureInfo.CurrentCulture;
        using var bold = new Font(Font, FontStyle.Bold);
        var heat = ChartPalette.Series(0, t.IsDark);
        var flags = TextFormatFlags.HorizontalCenter
            | TextFormatFlags.VerticalCenter
            | TextFormatFlags.NoPadding
            | TextFormatFlags.SingleLine;
        foreach (var (m, r) in _yearMonths)
        {
            int head = Font.Height + S(6);
            int dow = _yearCell;
            var dayFont = _yearFont ?? Font;
            bool current = m.Year == ZoneToday.Year && m.Month == ZoneToday.Month;
            TextRenderer.DrawText(
                g,
                m.ToString("MMMM", ci),
                bold,
                new Rectangle(r.Left + S(4), r.Top, r.Width, head),
                current ? t.Accent : t.Text,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            int cw = r.Width / 7;
            var ws = WeekStartOf(m);
            for (int i = 0; i < 7; i++)
            {
                TextRenderer.DrawText(
                    g,
                    ci.DateTimeFormat.GetShortestDayName(ws.AddDays(i).DayOfWeek),
                    dayFont,
                    new Rectangle(r.Left + i * cw, r.Top + head, cw, dow),
                    t.TextMuted,
                    flags);
            }

            foreach (var (d, c) in YearCells(m, r))
            {
                var cell = Rectangle.Inflate(c, -S(1), -S(1));
                int n = _yearCounts.GetValueOrDefault(d);
                bool work = RecurrenceRule.Has(_workDays, d.DayOfWeek);
                Color fore = work ? t.Text : t.TextMuted;
                if (n > 0)
                {
                    // sequential shading: one hue, light (few) to strong (busiest day of the year)
                    float k = 0.22f + 0.68f * (_yearMax <= 1 ? 1f : (n - 1) / (float)(_yearMax - 1));
                    var fill = ColorUtil.Blend(Surface, heat, k);
                    Painter.FillShape(g, fill, cell, S(3), CornerShape);
                    fore = ThemeContrast.Ratio(Color.White, fill) >= ThemeContrast.Ratio(t.Text, fill) && k > 0.55f ? Color.White : t.Text;
                }
                else if (d == _yearHot)
                {
                    Painter.FillShape(g, t.SurfaceHover, cell, S(3), CornerShape);
                }

                if (d == _date)
                {
                    Painter.DrawShape(g, t.Text, S(1.5f), cell, S(3), CornerShape);
                }

                if (d == ZoneToday)
                {
                    Painter.DrawShape(g, t.Accent, S(2f), Rectangle.Inflate(cell, -S(1), -S(1)), S(3), CornerShape);
                }

                TextRenderer.DrawText(g, d.Day.ToString(ci), d == ZoneToday ? _yearBold ?? bold : dayFont, cell, fore, flags);
            }
        }
    }

    private string YearTip(DateTime day)
    {
        var ci = CultureInfo.CurrentCulture;
        var occ = GetOccurrences(day, day.AddDays(1)).OrderBy(o => o.Start).ToList();
        string head = day.ToString("dddd d MMMM", ci);
        if (occ.Count == 0)
        {
            return head + "\nFree";
        }

        var lines = occ.Take(6).Select(o => (o.IsLong ? "All day" : o.Start.ToString("t", ci)) + "  " + o.Appointment.Subject);
        return head + $" · {occ.Count} appointment{(occ.Count == 1 ? "" : "s")}\n" + string.Join("\n", lines) + (occ.Count > 6
            ? $"\n…and {occ.Count - 6} more"
            : "");
    }

    /// <summary>
    /// Year view mouse: click selects a day, double-click opens it in the day view, a month name opens the month.
    /// </summary>
    private bool YearMouseDown(MouseEventArgs e)
    {
        if (_view != SchedulerView.Year)
        {
            return false;
        }

        if (YearMonthAt(e.Location) is DateTime m)
        {
            SelectedDate = m;
            View = SchedulerView.Month;
            return true;
        }

        if (YearDayAt(e.Location) is not DateTime d)
        {
            return true;
        }

        if (e.Clicks >= 2)
        {
            SelectedDate = d;
            View = SchedulerView.Day;
            return true;
        }

        _date = d; // keep the year view; just move the selection
        SelectionChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
        return true;
    }

    private bool YearMouseMove(MouseEventArgs e)
    {
        if (_view != SchedulerView.Year)
        {
            return false;
        }

        var d = YearDayAt(e.Location);
        Cursor = YearMonthAt(e.Location) != null || d != null ? Cursors.Hand : Cursors.Default;
        if (d != _yearHot)
        {
            _yearHot = d;
            Invalidate();
            if (d is DateTime day)
            {
                (_tip ??= new XToolTip()).ShowAt(YearTip(day), this, new Point(e.X + S(14), e.Y + S(18)), 6000);
            }
            else
            {
                _tip?.Hide(this);
            }
        }

        return true;
    }

    #endregion
}
