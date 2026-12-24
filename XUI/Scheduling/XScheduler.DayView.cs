using System.Globalization;
using XUI.Drawing;
using XUI.Theming;

namespace XUI.Scheduling;

public partial class XScheduler
{
    // day / work week / week layout
    private readonly List<(DateTime Day, XResource? Res, int Left, int Right)> _cols = [];

    private Rectangle _dayHeader;
    private Rectangle _resHeader;
    private Rectangle _allDayArea;
    private Rectangle _body;
    private int _rulerW;
    private int _startMin;
    private int _endMin;
    private int _bodyTop;
    private int _slotPx;
    private readonly Dictionary<int, int> _allDayHidden = []; // column index -> hidden all-day items

    private static bool MatchesResource(object? owner, XResource? r) => r == null || owner == null || Equals(owner, r.Id);

    private void LayoutDays()
    {
        _cols.Clear();
        _allDayHidden.Clear();
        var cr = ContentRect;
        var days = VisibleDays;
        IReadOnlyList<XResource?> res = GroupsByResource ? VisibleResources.Cast<XResource?>().ToList() : [null];
        _rulerW = MainRulerW + _extra.Count * ExtraRulerW;
        int resH = res[0] != null ? S(30) : 0;
        int dayH = S(50);
        int barH = S(24);
        _startMin = _workHoursOnly ? (int)_workStart.TotalMinutes : 0;
        _endMin = _workHoursOnly ? (int)_workEnd.TotalMinutes : 1440;
        _slotPx = S(_slotHeight);

        var occ = GetOccurrences(days[0], days[^1].AddDays(1));
        var dayIndex = days.Select((d, i) => (d, i)).ToDictionary(x => x.d, x => x.i);

        // all-day lanes per resource
        var allDay = new List<(AppointmentOccurrence O, int Res, int First, int Last, int Lane)>();
        int rows = 0;
        for (int ri = 0; ri < res.Count; ri++)
        {
            var lanes = new List<bool[]>();
            foreach (var o in occ.Where(o => o.IsLong && MatchesResource(ResourceOf(o), res[ri])))
            {
                int first = -1;
                int last = -1;
                for (int i = 0; i < days.Count; i++)
                {
                    if (days[i] < o.End && days[i].AddDays(1) > o.Start)
                    {
                        if (first < 0)
                        {
                            first = i;
                        }

                        last = i;
                    }
                }

                if (first < 0)
                {
                    continue;
                }

                int lane = 0;
                for (; ; lane++)
                {
                    if (lane == lanes.Count)
                    {
                        lanes.Add(new bool[days.Count]);
                    }

                    bool free = true;
                    for (int i = first; i <= last && free; i++)
                    {
                        free = !lanes[lane][i];
                    }

                    if (free)
                    {
                        break;
                    }
                }

                for (int i = first; i <= last; i++)
                {
                    lanes[lane][i] = true;
                }

                allDay.Add((o, ri, first, last, lane));
            }

            rows = Math.Max(rows, lanes.Count);
        }

        int maxRows = Math.Max(1, (int)(cr.Height * 0.28) / barH);
        int shownRows = Math.Min(rows, maxRows);
        int allDayH = Math.Max(1, shownRows) * barH + S(10);

        _resHeader = new Rectangle(0, cr.Top, Width, resH);
        _dayHeader = new Rectangle(0, cr.Top + resH, Width, dayH);
        _allDayArea = new Rectangle(0, _dayHeader.Bottom, Width, allDayH);
        _bodyTop = _allDayArea.Bottom + S(1);
        int bodyH = Math.Max(0, cr.Bottom - _bodyTop);
        int contentH = (_endMin - _startMin) / _timeScale * _slotPx;
        if (!_scrollInit && bodyH > 0)
        {
            _scrollInit = true;
            _scrollY = Math.Max(0, ((int)_workStart.TotalMinutes - _startMin) / _timeScale * _slotPx);
        }

        ConfigureScroll(new Rectangle(0, _bodyTop, Width, bodyH), contentH);
        _body = new Rectangle(_rulerW, _bodyTop, Math.Max(0, Width - _rulerW - ScrollBarW), bodyH);

        int n = res.Count * days.Count;
        double colW = (double)_body.Width / Math.Max(1, n);
        for (int ri = 0; ri < res.Count; ri++)
        {
            for (int di = 0; di < days.Count; di++)
            {
                int i = ri * days.Count + di;
                _cols.Add((days[di], res[ri], _rulerW + (int)Math.Round(i * colW), _rulerW + (int)Math.Round((i + 1) * colW)));
            }
        }

        // all-day bars
        foreach (var (o, ri, first, last, lane) in allDay)
        {
            if (lane >= shownRows)
            {
                for (int i = first; i <= last; i++)
                {
                    int ci = ri * days.Count + i;
                    _allDayHidden[ci] = _allDayHidden.GetValueOrDefault(ci) + 1;
                }

                continue;
            }

            var c1 = _cols[ri * days.Count + first];
            var c2 = _cols[ri * days.Count + last];
            bool before = o.Start < days[first];
            bool after = o.End > days[last].AddDays(1);
            var r = new Rectangle(c1.Left + S(3), _allDayArea.Top + S(5) + lane * barH, c2.Right - c1.Left - S(6), barH - S(3));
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

        // timed blocks, laid out in side-by-side lanes per column
        int gutter = S(10);
        for (int ci = 0; ci < _cols.Count; ci++)
        {
            var (day, r, left, right) = _cols[ci];
            var dayStart = day.AddMinutes(_startMin);
            var dayEnd = day.AddMinutes(_endMin);
            var segs = new List<(AppointmentOccurrence O, DateTime S, DateTime E)>();
            foreach (var o in occ)
            {
                if (o.IsLong || !MatchesResource(ResourceOf(o), r))
                {
                    continue;
                }

                var s = o.Start < dayStart ? dayStart : o.Start;
                var e = o.End > dayEnd ? dayEnd : o.End;
                if (o.Start == o.End && o.Start >= dayStart && o.Start < dayEnd)
                {
                    e = s.AddMinutes(Math.Max(15, _timeScale));
                }

                if (e <= s)
                {
                    continue;
                }

                // a minimum height so short items stay clickable
                var shown = e - s < TimeSpan.FromMinutes(_timeScale * 0.6) ? s.AddMinutes(_timeScale * 0.6) : e;
                segs.Add((o, s, shown));
            }

            segs.Sort((a, b) => a.S != b.S ? a.S.CompareTo(b.S) : b.E.CompareTo(a.E));
            var laneEnds = new List<DateTime>();
            var cluster = new List<(int Index, int Lane)>();
            DateTime clusterEnd = DateTime.MinValue;
            var placed = new (int Lane, int Lanes)[segs.Count];
            void Flush()
            {
                foreach (var (idx, ln) in cluster)
                {
                    placed[idx] = (ln, laneEnds.Count);
                }

                cluster.Clear();
                laneEnds.Clear();
            }

            for (int i = 0; i < segs.Count; i++)
            {
                if (segs[i].S >= clusterEnd && cluster.Count > 0)
                {
                    Flush();
                }

                int lane = laneEnds.FindIndex(t => t <= segs[i].S);
                if (lane < 0)
                {
                    lane = laneEnds.Count;
                    laneEnds.Add(segs[i].E);
                }
                else
                {
                    laneEnds[lane] = segs[i].E;
                }

                cluster.Add((i, lane));
                if (segs[i].E > clusterEnd)
                {
                    clusterEnd = segs[i].E;
                }
            }

            Flush();
            int usable = right - left - gutter;
            for (int i = 0; i < segs.Count; i++)
            {
                var (o, s, e) = segs[i];
                var (lane, lanes) = placed[i];
                double lw = (double)usable / lanes;
                int x = left + S(2) + (int)Math.Round(lane * lw);
                int w = (int)Math.Round(lw) - S(2);
                int y1 = YOf(s - day);
                int y2 = YOf(e - day);
                var box = new Rectangle(x, y1 + S(1), Math.Max(S(8), w), Math.Max(S(14), y2 - y1 - S(2)));
                _boxes.Add(new ApptBox
                {
                    Occ = o,
                    Bounds = box,
                    Style = BoxStyle.Block,
                    Vertical = true,
                    CanResizeStart = s == o.Start,
                    CanResizeEnd = e >= o.End || o.Start == o.End,
                    ContinuesBefore = s > o.Start,
                    ContinuesAfter = e < o.End
                });
            }
        }
    }

    /// <summary>
    /// Client Y of a time of day in the body (scrolled).
    /// </summary>
    private int YOf(TimeSpan t) => _bodyTop - _scrollY + (int)Math.Round((t.TotalMinutes - _startMin) / _timeScale * _slotPx);

    private Spot DaySpot(Point p)
    {
        EnsureLayout();
        if (_cols.Count == 0)
        {
            return default;
        }

        int x = Math.Clamp(p.X, _cols[0].Left, _cols[^1].Right - 1);
        if (_drag == DragKind.None && (p.X < _rulerW || p.X >= _body.Right))
        {
            return default;
        }

        int ci = _cols.FindIndex(c => x >= c.Left && x < c.Right);
        if (ci < 0)
        {
            return default;
        }

        var (day, res, _, _) = _cols[ci];
        int y = p.Y;
        if (_drag != DragKind.None)
        {
            // keep dragging in the area where it started (time grid or all-day row)
            if (_downAllDay)
            {
                return new Spot(day, res?.Id, true, true);
            }

            y = Math.Clamp(y, _body.Top, _body.Bottom - 1);
        }

        if (_allDayArea.Contains(new Point(x, y)) || _dayHeader.Contains(new Point(x, y)) && _drag == DragKind.None)
        {
            return _dayHeader.Contains(new Point(x, y)) ? default : new Spot(day, res?.Id, true, true);
        }

        if (y < _body.Top || y >= _body.Bottom)
        {
            return default;
        }

        int slot = (y - _bodyTop + _scrollY) / Math.Max(1, _slotPx);
        int min = Math.Clamp(_startMin + slot * _timeScale, _startMin, _endMin - _timeScale);
        return new Spot(day.AddMinutes(min), res?.Id, false, true);
    }

    /// <summary>
    /// Scrolls the day / week time grid so a time of day is visible.
    /// </summary>
    public void ScrollToTime(TimeSpan time)
    {
        EnsureLayout();
        int y = (int)((time.TotalMinutes - _startMin) / _timeScale * _slotPx);
        if (y < _scrollY)
        {
            SetScroll(y - _slotPx);
        }
        else if (y + _slotPx > _scrollY + _body.Height)
        {
            SetScroll(y + _slotPx * 2 - _body.Height);
        }
    }

    private Rectangle DaySelectionBounds()
    {
        EnsureLayout();
        if (_selStart is not DateTime s)
        {
            return Rectangle.Empty;
        }

        int ci = _cols.FindIndex(c => c.Day == s.Date && (c.Res == null || Equals(c.Res.Id, _selResource)));
        if (ci < 0)
        {
            return Rectangle.Empty;
        }

        var c = _cols[ci];
        if (_selAllDay)
        {
            return new Rectangle(c.Left, _allDayArea.Top + S(3), c.Right - c.Left, S(24));
        }

        int y = YOf(s.TimeOfDay);
        return new Rectangle(c.Left, Math.Max(_body.Top, y), c.Right - c.Left, _slotPx);
    }

    private void PaintDays(Graphics g, XTheme t)
    {
        if (_cols.Count == 0)
        {
            return;
        }

        var ci = CultureInfo.CurrentCulture;
        bool focused = Focused;
        var selFill = ColorUtil.WithAlpha(t.Accent, focused ? 60 : 36);

        // ---- body: working-hours shading, grid, selection ----
        var bodyClip = Rectangle.FromLTRB(0, _body.Top, Width - ScrollBarW, _body.Bottom);
        var st = g.Save();
        g.SetClip(bodyClip, System.Drawing.Drawing2D.CombineMode.Intersect);
        using (var off = new SolidBrush(OffHours))
        {
            foreach (var (day, _, l, r) in _cols)
            {
                bool workDay = RecurrenceRule.Has(_workDays, day.DayOfWeek);
                int ws = YOf(_workStart);
                int we = YOf(_workEnd);
                if (!workDay)
                {
                    g.FillRectangle(off, l, _body.Top, r - l, _body.Height);
                }
                else
                {
                    if (ws > _body.Top)
                    {
                        g.FillRectangle(off, l, _body.Top, r - l, ws - _body.Top);
                    }

                    if (we < _body.Bottom)
                    {
                        g.FillRectangle(off, l, we, r - l, _body.Bottom - we);
                    }
                }
            }
        }

        if (_selStart is DateTime ss && _selEnd is DateTime se && !_selAllDay)
        {
            using (var b = new SolidBrush(selFill))
            {
                foreach (var (day, res, l, r) in _cols)
                {
                    if (res != null && !Equals(res.Id, _selResource))
                    {
                        continue;
                    }

                    var a = ss > day ? ss : day;
                    var z = se < day.AddDays(1) ? se : day.AddDays(1);
                    if (z <= a)
                    {
                        continue;
                    }

                    int y1 = YOf(a - day);
                    int y2 = YOf(z - day);
                    g.FillRectangle(b, l + 1, y1, r - l - 1, y2 - y1);
                }
            }
        }

        using (var hour = new Pen(GridLine))
        {
            using (var half = new Pen(GridLineSoft))
            {
                for (int m = _startMin; m <= _endMin; m += _timeScale)
                {
                    int y = YOf(TimeSpan.FromMinutes(m));
                    if (y < _body.Top - 1 || y > _body.Bottom)
                    {
                        continue;
                    }

                    g.DrawLine(m % 60 == 0 ? hour : half, _rulerW, y, _body.Right, y);
                }
            }
        }

        g.Restore(st);

        // ---- vertical column lines (through header, all-day area and body) ----
        using (var line = new Pen(GridLine))
        {
            using (var strong = new Pen(ColorUtil.Blend(Surface, t.Text, t.IsDark ? 0.28f : 0.26f)))
            {
                int top = _cols[0].Res != null ? _resHeader.Top : _dayHeader.Top;
                for (int i = 0; i < _cols.Count; i++)
                {
                    bool resEdge = i > 0 && _cols[i].Res != _cols[i - 1].Res;
                    g.DrawLine(resEdge ? strong : line, _cols[i].Left, resEdge ? top : _dayHeader.Top + S(8), _cols[i].Left, _body.Bottom);
                }

                g.DrawLine(line, _body.Right, _dayHeader.Top + S(8), _body.Right, _body.Bottom);
                g.DrawLine(line, 0, _allDayArea.Top, Width, _allDayArea.Top);
                g.DrawLine(strong, 0, _allDayArea.Bottom, Width, _allDayArea.Bottom);
            }
        }

        // ---- resource header ----
        if (_cols[0].Res != null)
        {
            using var bold = new Font(Font, FontStyle.Bold);
            foreach (var grp in _cols.GroupBy(c => c.Res))
            {
                var r = Rectangle.FromLTRB(grp.First().Left, _resHeader.Top, grp.Last().Right, _resHeader.Bottom);
                var color = Charts.ChartPalette.Series(ResourceSlot(grp.Key!), t.IsDark);
                using (var b = new SolidBrush(color))
                {
                    g.FillRectangle(b, r.Left + S(1), r.Bottom - S(3), r.Width - S(1), S(3));
                }

                var tr = Rectangle.Inflate(r, -S(8), 0);
                if (grp.Key!.Glyph.Length > 0)
                {
                    Navigation.GlyphPainter.Draw(
                        g,
                        grp.Key.Glyph,
                        new Rectangle(tr.Left, r.Top, S(20), r.Height - S(3)),
                        t.TextMuted,
                        S(14f));
                    tr = Rectangle.FromLTRB(tr.Left + S(24), tr.Top, tr.Right, tr.Bottom);
                }

                DrawText(
                    g,
                    grp.Key.Name,
                    bold,
                    tr,
                    t.Text,
                    TextFormatFlags.Left
                        | TextFormatFlags.VerticalCenter
                        | TextFormatFlags.EndEllipsis
                        | TextFormatFlags.SingleLine
                        | TextFormatFlags.NoPrefix);
            }
        }

        // ---- day header ----
        using (var big = new Font(Font.FontFamily, Font.Size * 1.5f))
        {
            foreach (var (day, _, l, r) in _cols)
            {
                bool today = day == ZoneToday;
                var hr = Rectangle.FromLTRB(l + S(8), _dayHeader.Top + S(4), r - S(4), _dayHeader.Bottom - S(4));
                string name = (r - l) > S(110)
                    ? ci.DateTimeFormat.GetAbbreviatedDayName(day.DayOfWeek)
                    : ci.DateTimeFormat.GetShortestDayName(day.DayOfWeek);
                DrawText(
                    g,
                    name,
                    Font,
                    new Rectangle(hr.Left, hr.Top, hr.Width, Font.Height),
                    today ? t.Accent : t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                var num = day.Day.ToString(ci);
                var ns = TextRenderer.MeasureText(g, num, big, Size.Empty, TextFormatFlags.NoPadding);
                var nr = new Rectangle(hr.Left, hr.Top + Font.Height + S(1), ns.Width, ns.Height);
                if (today)
                {
                    int d = Math.Max(ns.Width, ns.Height) + S(8);
                    var pill = new Rectangle(nr.Left - S(4), nr.Top + (nr.Height - d) / 2, Math.Max(d, ns.Width + S(10)), d);
                    Painter.FillShape(g, t.Accent, pill, d / 2f, CornerShape);
                    DrawText(
                        g,
                        num,
                        big,
                        pill,
                        t.AccentText,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
                }
                else
                {
                    DrawText(g, num, big, nr, t.Text, TextFormatFlags.Left | TextFormatFlags.NoPadding);
                }
            }
        }

        PaintZoneCaptions(g, t);

        // ---- all-day area ----
        DrawText(
            g,
            "All day",
            Font,
            new Rectangle(S(4), _allDayArea.Top, _rulerW - S(10), S(28)),
            t.TextMuted,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
        if (_selStart is DateTime a1 && _selEnd is DateTime z1 && _selAllDay)
        {
            using (var b = new SolidBrush(selFill))
            {
                foreach (var (day, res, l, r) in _cols)
                {
                    if (day >= a1.Date && day < z1 && (res == null || Equals(res.Id, _selResource)))
                    {
                        g.FillRectangle(b, l + 1, _allDayArea.Top + 1, r - l - 1, _allDayArea.Height - 2);
                    }
                }
            }
        }

        foreach (var box in _boxes)
        {
            if (box.Style == BoxStyle.Bar)
            {
                PaintBox(g, t, box);
            }
        }

        foreach (var (col, hidden) in _allDayHidden)
        {
            var c = _cols[col];
            DrawText(
                g,
                $"+{hidden}",
                Font,
                Rectangle.FromLTRB(c.Left, _allDayArea.Bottom - Font.Height - S(2), c.Right - S(6), _allDayArea.Bottom - S(2)),
                t.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.SingleLine);
        }

        // ---- ruler ----
        st = g.Save();
        g.SetClip(Rectangle.FromLTRB(0, _body.Top, _rulerW, _body.Bottom), System.Drawing.Drawing2D.CombineMode.Intersect);
        bool h12 = ci.DateTimeFormat.ShortTimePattern.Contains('t');
        for (int m = (_startMin + 59) / 60 * 60; m < _endMin; m += 60)
        {
            int y = YOf(TimeSpan.FromMinutes(m));
            var time = DateTime.Today.AddMinutes(m);
            string label = m == 0 && !_workHoursOnly ? "" : h12 ? time.ToString("h tt", ci) : time.ToString("HH:mm", ci);
            DrawText(
                g,
                label,
                Font,
                new Rectangle(_rulerW - MainRulerW, y - Font.Height / 2, MainRulerW - S(10), Font.Height),
                t.TextMuted,
                TextFormatFlags.Right | TextFormatFlags.SingleLine);
        }

        g.Restore(st);
        PaintZoneRulers(g, t, ci, h12);

        // ---- timed blocks ----
        st = g.Save();
        g.SetClip(Rectangle.FromLTRB(_rulerW, _body.Top, _body.Right, _body.Bottom), System.Drawing.Drawing2D.CombineMode.Intersect);
        foreach (var box in _boxes)
        {
            if (box.Style == BoxStyle.Block)
            {
                PaintBox(g, t, box);
            }
        }

        // ---- current time ----
        var now = CurrentTime;
        if (_showCurrentTime && now.TimeOfDay.TotalMinutes >= _startMin && now.TimeOfDay.TotalMinutes < _endMin)
        {
            int y = YOf(now.TimeOfDay);
            using var pen = new Pen(t.Accent, S(2f));
            var todays = _cols.Where(c => c.Day == now.Date).ToList();
            if (todays.Count > 0)
            {
                using (var faint = new Pen(ColorUtil.WithAlpha(t.Accent, 90), 1f))
                {
                    g.DrawLine(faint, _rulerW, y, _body.Right, y);
                }

                foreach (var c in todays)
                {
                    g.DrawLine(pen, c.Left, y, c.Right, y);
                }

                int d = S(10);
                using var b = new SolidBrush(t.Accent);
                g.FillEllipse(b, todays[0].Left - d / 2, y - d / 2, d, d);
            }
        }

        g.Restore(st);
    }
}
