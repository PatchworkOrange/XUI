using System.ComponentModel;
using System.Drawing.Design;
using System.Globalization;
using XUI.Theming;

namespace XUI.Scheduling;

public partial class XScheduler
{
    private string _timeZoneId = "";
    private string _extraZones = "";
    private TimeZoneInfo _zone = TimeZoneInfo.Local;
    private IReadOnlyList<SchedulerTimeZones.Entry> _extra = [];
    private bool _showZoneCaptions = true;

    /// <summary>
    /// Most extra hour rulers the day / week views show.
    /// </summary>
    public const int MaxAdditionalTimeZones = 3;

    /// <summary>
    /// The time zone the scheduler shows times in (Windows or IANA id; empty = this computer's zone). Appointments with
    /// their own <see cref="XAppointment.TimeZoneId"/> are converted into it; the others keep their wall-clock times.
    /// </summary>
    [Category("Time zones"), DefaultValue(""), Description("Zone the scheduler shows times in (empty = this computer's zone).")]
    [TypeConverter(typeof(TimeZoneIdConverter)), Editor(typeof(TimeZoneEditor), typeof(UITypeEditor))]
    public string TimeZoneId
    {
        get => _timeZoneId;
        set
        {
            value = (value ?? "").Trim();
            if (_timeZoneId == value)
            {
                return;
            }

            _timeZoneId = value;
            _zone = SchedulerTimeZones.Find(value) ?? TimeZoneInfo.Local;
            RangeChanged();
            if (IsHandleCreated)
            {
                ScheduleReminderCheck();
            }
        }
    }

    /// <summary>
    /// The zone the scheduler shows times in.
    /// </summary>
    [Browsable(false)]
    public TimeZoneInfo DisplayTimeZone => _zone;

    /// <summary>
    /// Up to three more zones shown as extra hour rulers beside the day and week views, separated by ';'. Each entry is a
    /// zone id, optionally followed by "|caption" ("Tokyo Standard Time|Tokyo office").
    /// </summary>
    [Category("Time zones"), DefaultValue(""), Description("More zones shown as extra hour rulers in the day / week views (';'-separated ids, optional \"|caption\").")]
    [Editor(typeof(TimeZoneListEditor), typeof(UITypeEditor))]
    public string AdditionalTimeZones
    {
        get => _extraZones;
        set
        {
            _extraZones = value ?? "";
            _extra = [.. SchedulerTimeZones.ParseList(_extraZones).Take(MaxAdditionalTimeZones)];
            Relayout();
        }
    }

    /// <summary>
    /// The zones of <see cref="AdditionalTimeZones"/> that were found on this computer.
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<TimeZoneInfo> AdditionalTimeZoneInfos => [.. _extra.Select(e => e.Zone)];

    [Category("Time zones"), DefaultValue(true), Description("Day / week views name each hour ruler's zone above it when more than one ruler is shown.")]
    public bool ShowTimeZoneCaptions
    {
        get => _showZoneCaptions;
        set
        {
            _showZoneCaptions = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The scheduler's clock in its display zone (what "now" and "today" mean here).
    /// </summary>
    [Browsable(false)]
    public DateTime CurrentTime => SchedulerTimeZones.Convert(Clock(), TimeZoneInfo.Local, _zone);

    private DateTime ZoneToday => CurrentTime.Date;

    /// <summary>
    /// The zone an appointment's own times are in: its TimeZoneId, else the display zone (all-day items are never converted).
    /// </summary>
    public TimeZoneInfo TimeZoneOf(XAppointment a) =>
        a.AllDay || a.TimeZoneId.Length == 0 ? _zone : SchedulerTimeZones.Find(a.TimeZoneId) ?? _zone;

    /// <summary>
    /// An appointment time (in its own zone) as the scheduler shows it.
    /// </summary>
    public DateTime ToDisplayTime(XAppointment a, DateTime time) => SchedulerTimeZones.Convert(time, TimeZoneOf(a), _zone);

    /// <summary>
    /// A time as the scheduler shows it, converted into an appointment's own zone.
    /// </summary>
    public DateTime FromDisplayTime(XAppointment a, DateTime time) => SchedulerTimeZones.Convert(time, _zone, TimeZoneOf(a));

    private bool HasOwnZone(XAppointment a) => !TimeZoneOf(a).Equals(_zone);

    /// <summary>
    /// An appointment's occurrences overlapping [from, to) in display time (a series repeats in its own zone, so DST is honoured there).
    /// </summary>
    private IEnumerable<AppointmentOccurrence> OccurrencesOf(XAppointment a, DateTime from, DateTime to)
    {
        var z = TimeZoneOf(a);
        if (z.Equals(_zone))
        {
            return a.OccurrencesIn(from, to);
        }

        // zone offsets differ by at most ~26 hours: widen, convert, then clip to the window
        var qf = from > DateTime.MinValue.AddDays(3) ? from.AddDays(-2) : from;
        var qt = to < DateTime.MaxValue.AddDays(-3) ? to.AddDays(2) : to;
        return a.OccurrencesIn(qf, qt)
            .Select(o => o with
            {
                Start = SchedulerTimeZones.Convert(o.Start, z, _zone),
                End = SchedulerTimeZones.Convert(o.End, z, _zone)
            })
            .Where(o => o.Start < to && (o.End > from || o.End == o.Start && o.Start >= from));
    }

    /// <summary>
    /// Width of one extra ruler column.
    /// </summary>
    private int ExtraRulerW => S(62);

    private int MainRulerW => S(64);

    /// <summary>
    /// The ruler column labels: extra zones (left to right), then the display zone nearest the grid.
    /// </summary>
    private void PaintZoneRulers(Graphics g, XTheme t, CultureInfo ci, bool h12)
    {
        if (_extra.Count == 0)
        {
            return;
        }

        var day = _cols.Count > 0 && _cols.Any(c => c.Day == _date) ? _date : _cols.Count > 0 ? _cols[0].Day : _date;
        var state = g.Save();
        g.SetClip(Rectangle.FromLTRB(0, _body.Top, _rulerW - MainRulerW, _body.Bottom), System.Drawing.Drawing2D.CombineMode.Intersect);
        for (int k = 0; k < _extra.Count; k++)
        {
            var z = _extra[k].Zone;
            int x = k * ExtraRulerW;
            for (int m = (_startMin + 59) / 60 * 60; m < _endMin; m += 60)
            {
                if (m == 0 && !_workHoursOnly)
                {
                    continue;
                }

                int y = YOf(TimeSpan.FromMinutes(m));
                var there = SchedulerTimeZones.Convert(day.AddMinutes(m), _zone, z);
                string label = there.Minute != 0
                    ? there.ToString(h12 ? "h:mm" : "HH:mm", ci)
                    : h12 ? there.ToString("h tt", ci) : there.ToString("HH:mm", ci);
                if (there.Date != day.AddMinutes(m).Date && there.Hour == 0 && there.Minute == 0)
                {
                    label = there.ToString("ddd", ci);
                }

                DrawText(
                    g,
                    label,
                    Font,
                    new Rectangle(x, y - Font.Height / 2, ExtraRulerW - S(8), Font.Height),
                    t.TextMuted,
                    TextFormatFlags.Right | TextFormatFlags.SingleLine);
            }
        }

        g.Restore(state);
        using var sep = new Pen(GridLineSoft);
        for (int k = 1; k <= _extra.Count; k++)
        {
            g.DrawLine(sep, k * ExtraRulerW, _dayHeader.Top + S(8), k * ExtraRulerW, _body.Bottom);
        }
    }

    /// <summary>
    /// Captions above the ruler columns (zone name and UTC offset) when more than one ruler is shown.
    /// </summary>
    private void PaintZoneCaptions(Graphics g, XTheme t)
    {
        if (_extra.Count == 0 || !_showZoneCaptions)
        {
            return;
        }

        var day = _cols.Count > 0 ? _cols[0].Day : _date;
        var noon = day.AddHours(12);
        var cols = _extra.Select((e, k) => (e.Caption, Offset: SchedulerTimeZones.OffsetCaption(
            e.Zone,
            SchedulerTimeZones.Convert(noon, _zone, e.Zone)), X: k * ExtraRulerW, W: ExtraRulerW))
            .Append((Caption: _timeZoneId.Length == 0
                ? "Local"
                : SchedulerTimeZones.ShortName(_zone), Offset: SchedulerTimeZones.OffsetCaption(
                    _zone,
                    noon), X: _rulerW - MainRulerW, W: MainRulerW));
        var flags = TextFormatFlags.Right
            | TextFormatFlags.SingleLine
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.NoPadding;
        int bottom = _dayHeader.Bottom - S(6);
        foreach (var (caption, offset, x, w) in cols)
        {
            var r2 = new Rectangle(x + S(2), bottom - Font.Height, w - S(10), Font.Height);
            var r1 = new Rectangle(x + S(2), r2.Top - Font.Height, w - S(10), Font.Height);
            if (caption == offset)
            {
                DrawText(g, caption, Font, r2, t.Text, flags);
                continue;
            }

            DrawText(g, caption, Font, r1, t.Text, flags);
            DrawText(g, offset, Font, r2, t.TextMuted, flags);
        }
    }

    /// <summary>
    /// Tooltip line for an appointment kept in another zone: its times there.
    /// </summary>
    private string? ZoneTipLine(AppointmentOccurrence o)
    {
        var a = o.Appointment;
        if (!HasOwnZone(a))
        {
            return null;
        }

        var z = TimeZoneOf(a);
        var ci = CultureInfo.CurrentCulture;
        var s = FromDisplayTime(a, o.Start);
        var e = FromDisplayTime(a, o.End);
        return $"{s.ToString("t", ci)} – {e.ToString("t", ci)} {SchedulerTimeZones.ShortName(z)} time ({SchedulerTimeZones.OffsetCaption(z, s)})";
    }
}
