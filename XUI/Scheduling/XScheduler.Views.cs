using System.Globalization;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Scheduling;

public partial class XScheduler
{
    #region Month

    private readonly List<(DateTime Day, Rectangle Bounds)> _monthCells = [];

    private readonly List<(DateTime Day, Rectangle Bounds, int Count)> _moreLinks = [];
    private Rectangle _monthHeader;

    private void LayoutMonth()
    {
        _monthCells.Clear();
        _moreLinks.Clear();
        _vbar.Visible = false;
        _scrollY = 0;
        var cr = ContentRect;
        var (start, end) = MonthGridRange();
        int weeks = (end - start).Days / 7;
        _monthHeader = new Rectangle(0, cr.Top, Width, S(30));
        int top = _monthHeader.Bottom;
        double cw = Width / 7.0;
        double rh = (double)(cr.Bottom - top) / weeks;
        for (int i = 0; i < weeks * 7; i++)
        {
            int w = i / 7;
            int d = i % 7;
            var r = Rectangle.FromLTRB(
                (int)Math.Round(d * cw),
                top + (int)Math.Round(w * rh),
                (int)Math.Round((d + 1) * cw),
                top + (int)Math.Round((w + 1) * rh));
            _monthCells.Add((start.AddDays(i), r));
        }

        var occ = GetOccurrences(start, end);
        int numberH = Font.Height + S(10);
        int barH = Math.Max(S(20), Font.Height + S(5));
        for (int w = 0; w < weeks; w++)
        {
            var ws = start.AddDays(w * 7);
            var we = ws.AddDays(7);
            int rowTop = _monthCells[w * 7].Bounds.Top;
            int rowBottom = _monthCells[w * 7].Bounds.Bottom;
            int capacity = Math.Max(0, (rowBottom - rowTop - numberH - S(2)) / barH);
            var items = new List<(AppointmentOccurrence O, int First, int Last)>();
            foreach (var o in occ.Where(o => o.IsLong && o.Start < we && o.End > ws))
            {
                items.Add((o, Math.Max(0, (o.Start.Date - ws).Days), Math.Min(
                    6,
                    ((o.End > o.Start ? o.End.AddTicks(-1) : o.Start).Date - ws).Days)));
            }

            foreach (var o in occ.Where(o => !o.IsLong && o.Start >= ws && o.Start < we))
            {
                items.Add((o, (o.Start.Date - ws).Days, (o.Start.Date - ws).Days));
            }

            var lanes = new List<bool[]>();
            var placed = new List<(AppointmentOccurrence O, int First, int Last, int Lane)>();
            foreach (var (o, f, l) in items)
            {
                int lane = 0;
                for (; ; lane++)
                {
                    if (lane == lanes.Count)
                    {
                        lanes.Add(new bool[7]);
                    }

                    bool free = true;
                    for (int i = f; i <= l && free; i++)
                    {
                        free = !lanes[lane][i];
                    }

                    if (free)
                    {
                        break;
                    }
                }

                for (int i = f; i <= l; i++)
                {
                    lanes[lane][i] = true;
                }

                placed.Add((o, f, l, lane));
            }

            // per day: if it overflows, the last line becomes "+N more"
            var limit = new int[7];
            for (int d = 0; d < 7; d++)
            {
                int used = 0;
                for (int ln = 0; ln < lanes.Count; ln++)
                {
                    if (lanes[ln][d])
                    {
                        used = ln + 1;
                    }
                }

                limit[d] = capacity; // "+N more" goes in the date row, so every lane stays usable
            }

            var hidden = new int[7];
            foreach (var (o, f, l, lane) in placed)
            {
                int lim = int.MaxValue;
                for (int d = f; d <= l; d++)
                {
                    lim = Math.Min(lim, limit[d]);
                }

                if (lane >= lim)
                {
                    for (int d = f; d <= l; d++)
                    {
                        hidden[d]++;
                    }

                    continue;
                }

                var c1 = _monthCells[w * 7 + f].Bounds;
                var c2 = _monthCells[w * 7 + l].Bounds;
                var r = new Rectangle(c1.Left + S(3), rowTop + numberH + lane * barH, c2.Right - c1.Left - S(6), barH - S(2));
                bool before = o.Start < ws.AddDays(f);
                bool after = o.End > ws.AddDays(l + 1);
                _boxes.Add(new ApptBox
                {
                    Occ = o,
                    Bounds = r,
                    Style = o.IsLong ? BoxStyle.Bar : BoxStyle.Line,
                    ContinuesBefore = before && o.IsLong,
                    ContinuesAfter = after && o.IsLong,
                    CanResizeStart = o.IsLong && !before,
                    CanResizeEnd = o.IsLong && !after
                });
            }

            for (int d = 0; d < 7; d++)
            {
                if (hidden[d] == 0)
                {
                    continue;
                }

                var c = _monthCells[w * 7 + d].Bounds;
                var day = ws.AddDays(d);
                int numW = TextRenderer.MeasureText(
                    day.Day == 1 ? day.ToString("MMM d", CultureInfo.CurrentCulture) : day.Day.ToString(CultureInfo.CurrentCulture),
                    Font).Width + S(18);
                int avail = c.Width - numW - S(6);
                string text = $"+{hidden[d]} more";
                if (TextRenderer.MeasureText(text, Font).Width + S(6) > avail)
                {
                    text = $"+{hidden[d]}";
                }

                int tw = Math.Min(avail, TextRenderer.MeasureText(text, Font).Width + S(6));
                var r = new Rectangle(c.Right - tw - S(6), c.Top + S(3), tw, numberH - S(6));
                _moreLinks.Add((ws.AddDays(d), r, hidden[d]));
            }
        }
    }

    private Spot MonthSpot(Point p)
    {
        EnsureLayout();
        foreach (var (day, r) in _monthCells)
        {
            if (r.Contains(p))
            {
                return new Spot(day, null, true, true);
            }
        }

        if (_drag != DragKind.None && _monthCells.Count > 0)
        {
            // clamp drags that leave the grid to the nearest cell
            var q = new Point(Math.Clamp(p.X, 0, Width - 1), Math.Clamp(p.Y, _monthCells[0].Bounds.Top, _monthCells[^1].Bounds.Bottom - 1));
            foreach (var (day, r) in _monthCells)
            {
                if (r.Contains(q))
                {
                    return new Spot(day, null, true, true);
                }
            }
        }

        return default;
    }

    private DateTime? MoreLinkAt(Point p)
    {
        if (_view != SchedulerView.Month)
        {
            return null;
        }

        EnsureLayout();
        foreach (var (day, r, _) in _moreLinks)
        {
            if (r.Contains(p))
            {
                return day;
            }
        }

        return null;
    }

    private Rectangle MonthSelectionBounds()
    {
        EnsureLayout();
        if (_selStart is not DateTime s)
        {
            return Rectangle.Empty;
        }

        var c = _monthCells.FirstOrDefault(c => c.Day == s.Date);
        return c.Bounds.IsEmpty ? Rectangle.Empty : new Rectangle(c.Bounds.Left, c.Bounds.Top + Font.Height + S(10), c.Bounds.Width, S(24));
    }

    private void PaintMonth(Graphics g, XTheme t)
    {
        var ci = CultureInfo.CurrentCulture;
        if (_monthCells.Count == 0)
        {
            return;
        }

        var month = _date.Month;
        using (var off = new SolidBrush(OffHours))
        {
            using (var sel = new SolidBrush(ColorUtil.WithAlpha(t.Accent, Focused ? 60 : 36)))
            {
                foreach (var (day, r) in _monthCells)
                {
                    if (day.Month != month || !RecurrenceRule.Has(_workDays, day.DayOfWeek))
                    {
                        g.FillRectangle(off, r);
                    }

                    if (_selStart is DateTime a
                        && _selEnd is DateTime z
                        && day >= a.Date
                        && day < (z.TimeOfDay == TimeSpan.Zero ? z : z.Date.AddDays(1)))
                    {
                        g.FillRectangle(sel, r);
                    }
                }
            }
        }

        // weekday header
        for (int d = 0; d < 7; d++)
        {
            var r = _monthCells[d].Bounds;
            var hr = new Rectangle(r.Left + S(8), _monthHeader.Top, r.Width - S(8), _monthHeader.Height);
            var dow = _monthCells[d].Day.DayOfWeek;
            string name = r.Width > S(110) ? ci.DateTimeFormat.GetDayName(dow) : ci.DateTimeFormat.GetAbbreviatedDayName(dow);
            DrawText(
                g,
                name,
                Font,
                hr,
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }

        using (var line = new Pen(GridLine))
        {
            g.DrawLine(line, 0, _monthHeader.Bottom, Width, _monthHeader.Bottom);
            foreach (var (_, r) in _monthCells)
            {
                g.DrawLine(line, r.Left, r.Top, r.Left, r.Bottom);
                g.DrawLine(line, r.Left, r.Bottom - 1, r.Right, r.Bottom - 1);
            }
        }

        using var bold = new Font(Font, FontStyle.Bold);
        foreach (var (day, r) in _monthCells)
        {
            bool today = day == ZoneToday;
            string num = day.Day == 1 ? day.ToString("MMM d", ci) : day.Day.ToString(ci);
            var font = day.Day == 1 ? bold : Font;
            var ns = TextRenderer.MeasureText(g, num, font, Size.Empty, TextFormatFlags.NoPadding);
            var nr = new Rectangle(r.Left + S(8), r.Top + S(5), ns.Width, ns.Height);
            if (today)
            {
                var pill = new Rectangle(nr.Left - S(5), nr.Top - S(2), ns.Width + S(10), ns.Height + S(4));
                Painter.FillShape(g, t.Accent, pill, pill.Height / 2f, CornerShape);
                DrawText(
                    g,
                    num,
                    font,
                    pill,
                    t.AccentText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            else
            {
                DrawText(g, num, font, nr, day.Month == month ? t.Text : t.TextMuted, TextFormatFlags.Left | TextFormatFlags.NoPadding);
            }
        }

        foreach (var box in _boxes)
        {
            PaintBox(g, t, box);
        }

        foreach (var (_, r, n) in _moreLinks)
        {
            DrawText(
                g,
                r.Width >= TextRenderer.MeasureText($"+{n} more", Font).Width + S(6) ? $"+{n} more" : $"+{n}",
                Font,
                r,
                t.Accent,
                TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        }
    }

    #endregion

    #region Timeline

    private readonly List<(XResource? Res, int Top, int Bottom)> _tlRows = [];

    private Rectangle _tlHeader;
    private Rectangle _tlBody;
    private int _tlRowHeaderW;
    private int _tlSnap = 30;
    private double _tlDayW;
    private static readonly object s_unassigned = new();

    private void LayoutTimeline()
    {
        _tlRows.Clear();
        var cr = ContentRect;
        var days = VisibleDays;
        var res = VisibleResources;
        var occ = GetOccurrences(days[0], days[^1].AddDays(1));
        var rows = new List<XResource?>(res);
        bool unassigned = res.Count > 0 && occ.Any(o => ResourceOf(o) == null);
        if (res.Count == 0)
        {
            rows.Add(null);
        }

        _tlRowHeaderW = res.Count > 0 ? S(160) : 0;
        _tlHeader = new Rectangle(0, cr.Top, Width, S(52));
        int bodyTop = _tlHeader.Bottom;
        // row heights from lane counts
        int barH = Math.Max(S(26), Font.Height + S(8));
        int pad = S(6);
        var perRow = new List<List<(AppointmentOccurrence O, int Lane)>>();
        var rowKeys = rows.Select(r => (object?)r).ToList();
        if (unassigned)
        {
            rowKeys.Add(s_unassigned);
        }

        foreach (var key in rowKeys)
        {
            var items = occ
                .Where(o => key is XResource r ? Equals(ResourceOf(o), r.Id) : key == s_unassigned ? ResourceOf(o) == null : true)
                .ToList();
            var laneEnds = new List<DateTime>();
            var list = new List<(AppointmentOccurrence, int)>();
            foreach (var o in items)
            {
                var end = o.End > o.Start ? o.End : o.Start.AddMinutes(30);
                int lane = laneEnds.FindIndex(e => e <= o.Start);
                if (lane < 0)
                {
                    lane = laneEnds.Count;
                    laneEnds.Add(end);
                }
                else
                {
                    laneEnds[lane] = end;
                }

                list.Add((o, lane));
            }

            perRow.Add(list);
        }

        var heights = perRow.Select(l => Math.Max(S(56), (l.Count == 0 ? 1 : l.Max(x => x.Lane) + 1) * barH + pad * 2)).ToList();
        int contentH = heights.Sum();
        ConfigureScroll(new Rectangle(0, bodyTop, Width, Math.Max(0, cr.Bottom - bodyTop)), contentH);
        _tlBody = Rectangle.FromLTRB(_tlRowHeaderW, bodyTop, Width - ScrollBarW, cr.Bottom);
        _tlDayW = (double)_tlBody.Width / days.Count;
        double minPerPx = (TimelineHours.To - TimelineHours.From) / Math.Max(1, _tlDayW);
        _tlSnap = new[] { 5, 10, 15, 30, 60, 120, 240, 360, 720, 1440 }.FirstOrDefault(
            m => m >= Math.Max(_timeScale, minPerPx * S(6)),
            1440);

        int y = bodyTop - _scrollY;
        for (int i = 0; i < rowKeys.Count; i++)
        {
            var key = rowKeys[i];
            _tlRows.Add((key as XResource, y, y + heights[i]));
            foreach (var (o, lane) in perRow[i])
            {
                int x1 = XOfTime(o.Start);
                int x2 = XOfTime(o.End > o.Start ? o.End : o.Start.AddMinutes(30));
                bool before = o.Start < days[0];
                bool after = o.End > days[^1].AddDays(1);
                x1 = Math.Max(x1, _tlBody.Left);
                x2 = Math.Min(x2, _tlBody.Right);
                var r = new Rectangle(x1 + S(1), y + pad + lane * barH, Math.Max(S(8), x2 - x1 - S(2)), barH - S(3));
                _boxes.Add(new ApptBox
                {
                    Occ = o,
                    Bounds = r,
                    Style = BoxStyle.Bar,
                    ContinuesBefore = before,
                    ContinuesAfter = after,
                    CanResizeStart = !before,
                    CanResizeEnd = !after
                });
            }

            y += heights[i];
        }
    }

    /// <summary>
    /// Minutes of each day the timeline shows (the working hours with ShowWorkHoursOnly, else the whole day).
    /// </summary>
    private (double From, double To) TimelineHours => _workHoursOnly ? (_workStart.TotalMinutes, _workEnd.TotalMinutes) : (0, 1440);

    private int XOfTime(DateTime t)
    {
        var (h0, h1) = TimelineHours;
        double day = (t.Date - VisibleDays[0]).Days;
        double frac = Math.Clamp((t.TimeOfDay.TotalMinutes - h0) / (h1 - h0), 0, 1);
        return _tlBody.Left + (int)Math.Round((day + frac) * _tlDayW);
    }

    private Spot TimelineSpot(Point p)
    {
        EnsureLayout();
        if (_tlRows.Count == 0)
        {
            return default;
        }

        int x = p.X;
        int y = p.Y;
        if (_drag != DragKind.None)
        {
            x = Math.Clamp(x, _tlBody.Left, _tlBody.Right - 1);
            y = Math.Clamp(y, Math.Max(_tlBody.Top, _tlRows[0].Top), Math.Min(_tlBody.Bottom, _tlRows[^1].Bottom) - 1);
        }

        if (x < _tlBody.Left || x >= _tlBody.Right || y < _tlBody.Top || y >= _tlBody.Bottom)
        {
            return default;
        }

        int ri = _tlRows.FindIndex(r => y >= r.Top && y < r.Bottom);
        if (ri < 0)
        {
            return default;
        }

        double pos = (x - _tlBody.Left) / _tlDayW;
        int dayIdx = Math.Clamp((int)Math.Floor(pos), 0, VisibleDays.Count - 1);
        var (h0, h1) = TimelineHours;
        double min = h0 + (pos - dayIdx) * (h1 - h0);
        min = Math.Clamp(Math.Floor(min / _tlSnap) * _tlSnap, h0, h1 - Math.Min(_tlSnap, h1 - h0));
        var t = VisibleDays[dayIdx].AddMinutes(min);
        return new Spot(t, _tlRows[ri].Res?.Id, false, true);
    }

    private Rectangle TimelineSelectionBounds()
    {
        EnsureLayout();
        if (_selStart is not DateTime s || _selEnd is not DateTime e)
        {
            return Rectangle.Empty;
        }

        var row = _tlRows.FirstOrDefault(r => Equals(r.Res?.Id, _selResource));
        if (row.Bottom == 0)
        {
            return Rectangle.Empty;
        }

        int x1 = XOfTime(s);
        int x2 = XOfTime(e);
        return new Rectangle(x1, row.Top + S(6), Math.Max(S(120), x2 - x1), S(26));
    }

    private void PaintTimeline(Graphics g, XTheme t)
    {
        var ci = CultureInfo.CurrentCulture;
        var days = VisibleDays;
        var st = g.Save();
        g.SetClip(Rectangle.FromLTRB(0, _tlBody.Top, Width - ScrollBarW, _tlBody.Bottom), System.Drawing.Drawing2D.CombineMode.Intersect);
        // working-hours shading + selection
        using (var off = new SolidBrush(OffHours))
        {
            for (int i = 0; i < days.Count; i++)
            {
                int l = XOfTime(days[i]);
                int r = XOfTime(days[i].AddDays(1));
                if (!RecurrenceRule.Has(_workDays, days[i].DayOfWeek))
                {
                    g.FillRectangle(off, l, _tlBody.Top, r - l, _tlBody.Height);
                    continue;
                }

                int ws = XOfTime(days[i] + _workStart);
                int we = XOfTime(days[i] + _workEnd);
                g.FillRectangle(off, l, _tlBody.Top, ws - l, _tlBody.Height);
                g.FillRectangle(off, we, _tlBody.Top, r - we, _tlBody.Height);
            }
        }

        if (_selStart is DateTime a && _selEnd is DateTime z)
        {
            foreach (var row in _tlRows.Where(r => Equals(r.Res?.Id, _selResource)))
            {
                using (var b = new SolidBrush(ColorUtil.WithAlpha(t.Accent, Focused ? 60 : 36)))
                {
                    g.FillRectangle(b, XOfTime(a), row.Top, Math.Max(1, XOfTime(z) - XOfTime(a)), row.Bottom - row.Top);
                }
            }
        }

        // grid
        using (var line = new Pen(GridLine))
        {
            using (var soft = new Pen(GridLineSoft))
            {
                double hrs = (TimelineHours.To - TimelineHours.From) / 60;
                double pxPerHour = _tlDayW / hrs;
                int tick = pxPerHour >= S(20) ? 1 : pxPerHour >= S(8) ? 3 : pxPerHour >= S(5) ? 6 : 24;
                for (int i = 0; i < days.Count; i++)
                {
                    g.DrawLine(line, XOfTime(days[i]), _tlBody.Top, XOfTime(days[i]), _tlBody.Bottom);
                    if (tick < 24)
                    {
                        for (int h = tick; h < 24; h += tick)
                        {
                            if (h * 60 <= TimelineHours.From || h * 60 >= TimelineHours.To)
                            {
                                continue;
                            }

                            int x = XOfTime(days[i].AddHours(h));
                            g.DrawLine(soft, x, _tlBody.Top, x, _tlBody.Bottom);
                        }
                    }
                }

                foreach (var row in _tlRows)
                {
                    g.DrawLine(line, 0, row.Bottom - 1, Width, row.Bottom - 1);
                }
            }
        }

        foreach (var box in _boxes)
        {
            PaintBox(g, t, box);
        }

        // current time
        var now = CurrentTime;
        if (_showCurrentTime && now >= days[0] && now < days[^1].AddDays(1))
        {
            int x = XOfTime(now);
            using var pen = new Pen(t.Accent, S(2f));
            g.DrawLine(pen, x, _tlBody.Top, x, _tlBody.Bottom);
        }

        // row headers
        if (_tlRowHeaderW > 0)
        {
            using (var b = new SolidBrush(Surface))
            {
                g.FillRectangle(b, 0, _tlBody.Top, _tlRowHeaderW, _tlBody.Height);
            }

            using var bold = new Font(Font, FontStyle.Bold);
            foreach (var (res, top, bottom) in _tlRows)
            {
                var r = Rectangle.FromLTRB(0, top, _tlRowHeaderW, bottom);
                if (res != null)
                {
                    using (var b = new SolidBrush(Charts.ChartPalette.Series(ResourceSlot(res), t.IsDark)))
                    {
                        g.FillRectangle(b, r.Left, r.Top + S(1), S(4), r.Height - S(3));
                    }
                }

                var tr = Rectangle.FromLTRB(r.Left + S(14), r.Top, r.Right - S(8), r.Bottom);
                if (res?.Glyph.Length > 0)
                {
                    Navigation.GlyphPainter.Draw(g, res.Glyph, new Rectangle(tr.Left, r.Top, S(20), r.Height), t.TextMuted, S(15f));
                    tr = Rectangle.FromLTRB(tr.Left + S(26), tr.Top, tr.Right, tr.Bottom);
                }

                DrawText(
                    g,
                    res?.Name ?? "Unassigned",
                    res != null ? bold : Font,
                    tr,
                    res != null ? t.Text : t.TextMuted,
                    TextFormatFlags.Left
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.WordBreak);
            }

            using var p = new Pen(GridLine);
            g.DrawLine(p, _tlRowHeaderW, _tlBody.Top, _tlRowHeaderW, _tlBody.Bottom);
        }

        g.Restore(st);
        // header: day labels and hour ticks
        using (var line = new Pen(GridLine))
        {
            g.DrawLine(line, 0, _tlHeader.Bottom - 1, Width, _tlHeader.Bottom - 1);
            double pxH = _tlDayW / ((TimelineHours.To - TimelineHours.From) / 60);
            int tick = pxH >= S(40) ? 2 : pxH >= S(18) ? 3 : pxH >= S(10) ? 6 : pxH >= S(6) ? 12 : 24;
            bool h12 = ci.DateTimeFormat.ShortTimePattern.Contains('t');
            for (int i = 0; i < days.Count; i++)
            {
                int l = XOfTime(days[i]);
                int r = XOfTime(days[i].AddDays(1));
                bool today = days[i] == ZoneToday;
                g.DrawLine(line, l, _tlHeader.Top + S(6), l, _tlHeader.Bottom);
                string label = _tlDayW > S(130)
                    ? days[i].ToString("ddd d MMM", ci)
                    : _tlDayW > S(60) ? days[i].ToString("ddd d", ci) : days[i].Day.ToString(ci);
                var hr = Rectangle.FromLTRB(l + S(6), _tlHeader.Top + S(4), r - S(2), _tlHeader.Top + S(4) + Font.Height + S(4));
                if (today)
                {
                    Painter.FillShape(g, ColorUtil.WithAlpha(t.Accent, 40), Rectangle.Inflate(hr, S(2), 0), S(4f), CornerShape);
                }

                DrawText(
                    g,
                    label,
                    Font,
                    hr,
                    today ? t.Accent : t.Text,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
                if (tick < 24)
                {
                    for (int h = tick; h < 24; h += tick)
                    {
                        if (h * 60 <= TimelineHours.From || h * 60 >= TimelineHours.To)
                        {
                            continue;
                        }

                        int x = XOfTime(days[i].AddHours(h));
                        string hl = h12 ? DateTime.Today.AddHours(h).ToString("h tt", ci) : $"{h:00}:00";
                        DrawText(
                            g,
                            hl,
                            Font,
                            new Rectangle(x - S(40), _tlHeader.Bottom - Font.Height - S(4), S(80), Font.Height),
                            t.TextMuted,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.SingleLine);
                    }
                }
            }
        }
    }

    #endregion

    #region Agenda

    private readonly List<(DateTime Day, Rectangle Bounds)> _agendaGroups = [];

    private bool _agendaEmpty;

    private void LayoutAgenda()
    {
        _agendaGroups.Clear();
        var cr = ContentRect;
        var days = VisibleDays;
        var occ = GetOccurrences(days[0], days[^1].AddDays(1));
        int itemH = Math.Max(S(46), Font.Height * 2 + S(14));
        int gap = S(10);
        var groups = new List<(DateTime Day, List<AppointmentOccurrence> Items)>();
        foreach (var d in days)
        {
            var items = occ.Where(o => o.Start < d.AddDays(1) && (o.End > d || o.End == o.Start && o.Start >= d)).ToList();
            if (items.Count > 0)
            {
                groups.Add((d, items));
            }
        }

        _agendaEmpty = groups.Count == 0;
        int contentH = groups.Sum(gp => gp.Items.Count * itemH + gap * 2) + S(8);
        ConfigureScroll(cr, contentH);
        int y = cr.Top + S(8) - _scrollY;
        int dateW = S(120);
        int right = Width - ScrollBarW - S(12);
        foreach (var (day, items) in groups)
        {
            int h = items.Count * itemH + gap;
            _agendaGroups.Add((day, new Rectangle(S(12), y, right - S(12), h)));
            int iy = y + gap / 2;
            foreach (var o in items)
            {
                _boxes.Add(new ApptBox
                {
                    Occ = o,
                    Bounds = new Rectangle(S(12) + dateW, iy, right - S(12) - dateW, itemH - S(4)),
                    Style = BoxStyle.Line,
                    ContinuesBefore = o.Start < day,
                    ContinuesAfter = o.End > day.AddDays(1)
                });
                iy += itemH;
            }

            y += h + gap;
        }
    }

    private void PaintAgenda(Graphics g, XTheme t)
    {
        var ci = CultureInfo.CurrentCulture;
        var cr = ContentRect;
        if (_agendaEmpty)
        {
            DrawText(
                g,
                $"Nothing scheduled from {VisibleStart.ToString("d", ci)} to {VisibleEnd.AddDays(-1).ToString("d", ci)}",
                Font,
                cr,
                t.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        using var big = new Font(Font.FontFamily, Font.Size * 1.9f);
        using var bold = new Font(Font, FontStyle.Bold);
        using var line = new Pen(GridLine);
        foreach (var (day, r) in _agendaGroups)
        {
            if (r.Bottom < cr.Top || r.Top > cr.Bottom)
            {
                continue;
            }

            bool today = day == ZoneToday;
            var num = new Rectangle(r.Left, r.Top + S(6), S(52), big.Height);
            if (today)
            {
                Painter.FillShape(
                    g,
                    t.Accent,
                    Rectangle.Inflate(new Rectangle(num.Left, num.Top, S(48), num.Height), -S(2), -S(2)),
                    S(8f),
                    CornerShape);
            }

            DrawText(
                g,
                day.Day.ToString(ci),
                big,
                new Rectangle(num.Left, num.Top, S(48), num.Height),
                today ? t.AccentText : t.Text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            DrawText(
                g,
                ci.DateTimeFormat.GetAbbreviatedDayName(day.DayOfWeek),
                bold,
                new Rectangle(r.Left + S(56), num.Top + S(2), S(64), Font.Height),
                today ? t.Accent : t.Text,
                TextFormatFlags.Left | TextFormatFlags.NoPadding);
            DrawText(
                g,
                day.ToString("MMM yyyy", ci),
                Font,
                new Rectangle(r.Left + S(56), num.Top + S(2) + Font.Height, S(64), Font.Height),
                t.TextMuted,
                TextFormatFlags.Left | TextFormatFlags.NoPadding);
            g.DrawLine(line, r.Left, r.Bottom + S(4), r.Right, r.Bottom + S(4));
        }

        foreach (var box in _boxes)
        {
            PaintAgendaItem(g, t, box, bold);
        }
    }

    private void PaintAgendaItem(Graphics g, XTheme t, ApptBox box, Font bold)
    {
        var ci = CultureInfo.CurrentCulture;
        var o = box.Occ;
        var a = o.Appointment;
        var r = box.Bounds;
        bool sel = IsSelected(o);
        var (color, glyph) = Style(o);
        if (sel)
        {
            Painter.FillShape(g, Tint(color, false), r, S(6f), CornerShape);
        }

        int timeW = S(150);
        string time = a.AllDay || box.ContinuesBefore && box.ContinuesAfter ? "All day"
            : box.ContinuesBefore ? $"until {o.End.ToString("t", ci)}"
            : box.ContinuesAfter ? $"from {o.Start.ToString("t", ci)}"
            : $"{o.Start.ToString("t", ci)} – {o.End.ToString("t", ci)}";
        DrawText(
            g,
            time,
            Font,
            new Rectangle(r.Left + S(10), r.Top, timeW - S(10), r.Height),
            t.TextMuted,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis);
        Painter.FillShape(g, color, new Rectangle(r.Left + timeW, r.Top + S(6), S(4), r.Height - S(12)), S(2f), CornerShape);
        var tr = Rectangle.FromLTRB(r.Left + timeW + S(14), r.Top + S(5), r.Right - S(10), r.Bottom - S(5));
        string icons = (o.IsRecurring ? "" : "") + glyph;
        var flags = TextFormatFlags.Left
            | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.NoPadding;
        int lh = Font.Height;
        DrawText(
            g,
            a.Subject.Length > 0 ? a.Subject : "(no subject)",
            bold,
            new Rectangle(tr.Left, tr.Top, tr.Width - S(24), lh),
            t.Text,
            flags);
        if (icons.Length > 0)
        {
            DrawText(
                g,
                icons,
                Navigation.GlyphPainter.GetFont(Font.Height * 0.8f),
                new Rectangle(tr.Right - S(40), tr.Top, S(40), lh),
                t.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.NoPadding);
        }

        var details = new List<string>();
        if (a.Location.Length > 0)
        {
            details.Add(a.Location);
        }

        if (GroupsByResourceAnyView && Resources.Find(a.ResourceId) is { } res)
        {
            details.Add(res.Name);
        }

        details.Add(GetLabelName(a.Label));
        if (a.Status != AppointmentStatus.Busy)
        {
            details.Add(StatusText(a.Status));
        }

        DrawText(g, string.Join("  ·  ", details), Font, new Rectangle(tr.Left, tr.Top + lh + S(2), tr.Width, lh), t.TextMuted, flags);
        if (sel)
        {
            Painter.DrawShape(g, t.Text, S(1.5f), r, S(6f), CornerShape);
        }
    }

    private bool GroupsByResourceAnyView => VisibleResources.Count > 0;

    #endregion
}
