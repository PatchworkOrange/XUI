using System.ComponentModel;

namespace XUI.Scheduling;

/// <summary>
/// An appointment of <see cref="XScheduler"/>. Set <see cref="Recurrence"/> to make it a series; individual
/// occurrences can be deleted (<see cref="Exceptions"/>) or detached into their own appointment.
/// </summary>
[TypeConverter(typeof(ExpandableObjectConverter))]
public class XAppointment
{
    private string _subject = "";
    private string _location = "";
    private string _description = "";
    private DateTime _start = DateTime.Today.AddHours(9);
    private DateTime _end = DateTime.Today.AddHours(10);
    private bool _allDay;
    private bool _locked;
    private int _label;
    private AppointmentStatus _status;
    private object? _resourceId;
    private RecurrenceRule? _recurrence;
    private string _timeZoneId = "";

    public XAppointment()
    {
    }

    public XAppointment(string subject, DateTime start, DateTime end)
    {
        _subject = subject ?? "";
        _start = start;
        _end = end < start ? start : end;
    }

    internal XScheduler? Owner
 { get; set; }

    private void Changed() => Owner?.OnAppointmentChanged(this);

    /// <summary>
    /// Stable identifier (iCalendar UID).
    /// </summary>
    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Subject
    {
        get => _subject;
        set
        {
            _subject = value ?? "";
            Changed();
        }
    }

    public string Location
    {
        get => _location;
        set
        {
            _location = value ?? "";
            Changed();
        }
    }

    public string Description
    {
        get => _description;
        set
        {
            _description = value ?? "";
            Changed();
        }
    }

    /// <summary>
    /// Start (for all-day appointments the time part is ignored).
    /// </summary>
    public DateTime Start
    {
        get => _start;
        set
        {
            var d = Duration;
            _start = value;
            if (_end < _start)
            {
                _end = _start + d;
            }

            Changed();
        }
    }

    /// <summary>
    /// End, exclusive (an all-day appointment on the 3rd ends on the 4th at 00:00).
    /// </summary>
    public DateTime End
    {
        get => _end;
        set
        {
            _end = value < _start ? _start : value;
            Changed();
        }
    }

    public bool AllDay
    {
        get => _allDay;
        set
        {
            _allDay = value;
            Changed();
        }
    }

    /// <summary>
    /// Category slot (0-7) into the scheduler's label colors; -1 for none (neutral).
    /// </summary>
    public int Label
    {
        get => _label;
        set
        {
            _label = Math.Clamp(value, -1, 7);
            Changed();
        }
    }

    public AppointmentStatus Status
    {
        get => _status;
        set
        {
            _status = value;
            Changed();
        }
    }

    /// <summary>
    /// Id of the <see cref="XResource"/> this appointment belongs to (null = every resource / unassigned).
    /// </summary>
    public object? ResourceId
    {
        get => _resourceId;
        set
        {
            _resourceId = value;
            Changed();
        }
    }

    /// <summary>
    /// Read-only for the user: can't be dragged, resized, deleted or edited.
    /// </summary>
    public bool Locked
    {
        get => _locked;
        set
        {
            _locked = value;
            Changed();
        }
    }

    /// <summary>
    /// Minutes before Start for a reminder (null = none); raised through XScheduler.ReminderDue.
    /// </summary>
    public int? ReminderMinutes
 { get; set; }

    public object? Tag
 { get; set; }

    /// <summary>
    /// The zone Start / End are in (Windows or IANA id). Empty = "floating": the times are read in whatever zone the
    /// scheduler shows. A series with a zone repeats at the same wall-clock time there, across daylight-saving changes.
    /// </summary>
    [TypeConverter(typeof(TimeZoneIdConverter)), DefaultValue("")]
    public string TimeZoneId
    {
        get => _timeZoneId;
        set
        {
            _timeZoneId = (value ?? "").Trim();
            Changed();
        }
    }

    /// <summary>
    /// Makes the appointment repeat. Occurrences keep the time of day and duration of Start / End.
    /// </summary>
    public RecurrenceRule? Recurrence
    {
        get => _recurrence;
        set
        {
            _recurrence = value;
            Changed();
        }
    }

    /// <summary>
    /// Start times of deleted (or detached) occurrences of a series.
    /// </summary>
    public HashSet<DateTime> Exceptions { get; } = [];

    [Browsable(false)]
    public TimeSpan Duration => _end - _start;

    [Browsable(false)]
    public bool IsRecurring => _recurrence != null;

    /// <summary>
    /// All-day or 24 hours or longer: shown in the all-day area of the day and week views.
    /// </summary>
    [Browsable(false)]
    public bool IsLong => _allDay || _end - _start >= TimeSpan.FromDays(1);

    /// <summary>
    /// Changes Start and End together without the "End before Start" clamp in between.
    /// </summary>
    public void SetTimes(DateTime start, DateTime end)
    {
        _start = start;
        _end = end < start ? start : end;
        Changed();
    }

    /// <summary>
    /// A copy (new Id, not in any scheduler) with the same fields, recurrence and exceptions.
    /// </summary>
    public XAppointment Clone()
    {
        var c = new XAppointment(_subject, _start, _end)
        {
            _location = _location,
            _description = _description,
            _allDay = _allDay,
            _label = _label,
            _status = _status,
            _resourceId = _resourceId,
            _locked = _locked,
            _timeZoneId = _timeZoneId,
            ReminderMinutes = ReminderMinutes,
            Tag = Tag,
            _recurrence = _recurrence?.Clone(),
        };
        foreach (var e in Exceptions)
        {
            c.Exceptions.Add(e);
        }

        return c;
    }

    /// <summary>
    /// Copies every field except Id from another appointment (used by the editor's Save).
    /// </summary>
    public void CopyFrom(XAppointment o)
    {
        _subject = o._subject;
        _location = o._location;
        _description = o._description;
        _start = o._start;
        _end = o._end;
        _allDay = o._allDay;
        _label = o._label;
        _status = o._status;
        _resourceId = o._resourceId;
        _locked = o._locked;
        _timeZoneId = o._timeZoneId;
        ReminderMinutes = o.ReminderMinutes;
        _recurrence = o._recurrence?.Clone();
        Exceptions.Clear();
        foreach (var e in o.Exceptions)
        {
            Exceptions.Add(e);
        }

        Changed();
    }

    /// <summary>
    /// The occurrences that overlap [from, to): one for a plain appointment, the expanded series for a recurring one.
    /// </summary>
    public IEnumerable<AppointmentOccurrence> OccurrencesIn(DateTime from, DateTime to)
    {
        var (s, e) = EffectiveTimes(_start, _end);
        if (_recurrence == null)
        {
            if (s < to && (e > from || e == s && s >= from))
            {
                yield return new AppointmentOccurrence(this, s, e, false, _start);
            }

            yield break;
        }

        var dur = e - s;
        // look back by the duration so long occurrences starting before the window still show
        foreach (var os in _recurrence.Occurrences(_start, from - dur - TimeSpan.FromDays(1), to))
        {
            if (Exceptions.Contains(os))
            {
                continue;
            }

            var (a, b) = EffectiveTimes(os, os + (_end - _start));
            if (a < to && b > from)
            {
                yield return new AppointmentOccurrence(this, a, b, true, os);
            }
        }
    }

    private (DateTime, DateTime) EffectiveTimes(DateTime s, DateTime e) =>
        _allDay ? (s.Date, e.Date > s.Date ? e.Date : s.Date.AddDays(1)) : (s, e);

    public override string ToString() => $"{_subject} ({_start:g})";
}
