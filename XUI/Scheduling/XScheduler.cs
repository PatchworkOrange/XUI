using System.ComponentModel;
using System.Globalization;
using XUI.Charts;
using XUI.Controls;
using XUI.Drawing;
using XUI.Editors;
using XUI.Theming;

namespace XUI.Scheduling;

/// <summary>
/// Outlook-style scheduler: Day, Work week, Week, Month, Timeline and Agenda views over an appointment collection, with
/// recurrence (iCalendar RRULE), resources (side-by-side columns in day/week, rows in the timeline), drag to move /
/// resize / copy (Ctrl), drag across empty time to select and type to create, a full appointment editor, a context
/// menu, label colors from the validated chart palette, busy-status stripes, working hours, a current-time line,
/// iCalendar import / export and an optional linked <see cref="XCalendar"/> date navigator.
/// </summary>
[ToolboxItem(true)]
[DefaultEvent(nameof(AppointmentDoubleClick)), DefaultProperty(nameof(View))]
[Designer("XUI.Design.XSchedulerDesigner, XUI")]
[Design.SmartTag(nameof(View), nameof(TimeScale), nameof(WorkDayStart), nameof(WorkDayEnd), nameof(WorkDays), nameof(GroupByResource), nameof(ShowNavigationBar), nameof(DateNavigator), nameof(LabelNames), nameof(TimeZoneId), nameof(AdditionalTimeZones), nameof(AllowDrop), nameof(AllowDragOut))]
[Docking(DockingBehavior.Ask)]
[Description("Calendar with day, week, month, timeline and agenda views, recurrence, resources and drag-and-drop.")]
public partial class XScheduler : XControl
{
    private SchedulerView _view = SchedulerView.Week;
    private DateTime _date = DateTime.Today;
    private int _timeScale = 30;
    private int _slotHeight = 22;
    private int _timelineDays = 7;
    private int _agendaDays = 14;
    private TimeSpan _workStart = TimeSpan.FromHours(8);
    private TimeSpan _workEnd = TimeSpan.FromHours(17);
    private WeekDays _workDays = WeekDays.WorkDays;
    private Day _firstDay = Day.Default;
    private bool _showNav = true;
    private bool _showCurrentTime = true;
    private bool _groupByResource;
    private bool _workHoursOnly;
    private bool _allowEdit = true;
    private bool _allowDrag = true;
    private bool _allowCreate = true;
    private string _labelNames = "Work;Personal;Important;Travel;Family;Vacation;Birthday;Other";
    private XCalendar? _navigator;
    private readonly XScrollBar _vbar = new() { Orientation = Orientation.Vertical };
    private XToolTip? _tip;
    private object? _tipKey;
    private bool _dirty = true;

    public XScheduler()
    {
        Appointments = new XAppointmentCollection(this);
        Resources = new XResourceCollection(this);
        SetStyle(ControlStyles.Selectable, true);
        _vbar.Scroll += (_, _) =>
        {
            SetScroll(_vbar.Value);
        };
        _vbar.Cursor = Cursors.Default;
        _vbar.Visible = false;
        Controls.Add(_vbar);
        AnimationDuration = 0;
    }

    protected override Size DefaultSize => new(760, 520);

    #region Events

    public event EventHandler<AppointmentEventArgs>? AppointmentClick;

    /// <summary>
    /// Double-click (or Enter) on an appointment; cancel to stop the built-in editor from opening.
    /// </summary>
    public event EventHandler<AppointmentCancelEventArgs>? AppointmentDoubleClick;

    public event EventHandler<AppointmentChangingEventArgs>? AppointmentChanging;
    public event EventHandler<AppointmentEventArgs>? AppointmentChanged;

    /// <summary>
    /// A new appointment (from the editor, typing over a selection, or the context menu) is about to be added.
    /// </summary>
    public event EventHandler<AppointmentCancelEventArgs>? AppointmentAdding;

    public event EventHandler<AppointmentEventArgs>? AppointmentAdded;
    public event EventHandler<AppointmentCancelEventArgs>? AppointmentDeleting;
    public event EventHandler<AppointmentFormattingEventArgs>? AppointmentFormatting;

    /// <summary>
    /// The selected time range or appointment changed.
    /// </summary>
    public event EventHandler? SelectionChanged;

    /// <summary>
    /// The view or the date range shown changed.
    /// </summary>
    public event EventHandler? VisibleRangeChanged;

    /// <summary>
    /// Raised before the built-in editor opens; cancel to show your own.
    /// </summary>
    public event EventHandler<AppointmentCancelEventArgs>? EditorShowing;

    #endregion

    #region Properties

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XAppointmentCollection Appointments { get; }

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XResourceCollection Resources { get; }

    [Category("Appearance"), DefaultValue(SchedulerView.Week)]
    public SchedulerView View
    {
        get => _view;
        set
        {
            if (_view == value)
            {
                return;
            }

            _view = value;
            _scrollY = 0;
            _scrollInit = false;
            CancelInline();
            RangeChanged();
        }
    }

    /// <summary>
    /// The date the view is built around (Day: that day; weeks: the week containing it; Month: its month).
    /// </summary>
    [Category("Behavior")]
    public DateTime SelectedDate
    {
        get => _date;
        set
        {
            value = value.Date;
            if (_date == value)
            {
                return;
            }

            _date = value;
            CancelInline();
            RangeChanged();
        }
    }

    private bool ShouldSerializeSelectedDate() => false;

    [Category("Behavior"), DefaultValue(30), Description("Minutes per time slot in the day / week views (5, 6, 10, 15, 20, 30 or 60).")]
    public int TimeScale
    {
        get => _timeScale;
        set
        {
            int[] ok = [5, 6, 10, 15, 20, 30, 60];
            _timeScale = ok.MinBy(v => Math.Abs(v - value));
            Relayout();
        }
    }

    [Category("Layout"), DefaultValue(22), Description("Height of one time slot (96-DPI pixels).")]
    public int SlotHeight
    {
        get => _slotHeight;
        set
        {
            _slotHeight = Math.Clamp(value, 12, 80);
            Relayout();
        }
    }

    [Category("Behavior"), Description("Start of the working day (shaded differently, first hour scrolled into view).")]
    public TimeSpan WorkDayStart
    {
        get => _workStart;
        set
        {
            _workStart = Clamp(value);
            if (_workEnd <= _workStart)
            {
                _workEnd = _workStart + TimeSpan.FromHours(1);
            }

            Relayout();
        }
    }

    private bool ShouldSerializeWorkDayStart() => _workStart != TimeSpan.FromHours(8);
    private void ResetWorkDayStart() => WorkDayStart = TimeSpan.FromHours(8);

    [Category("Behavior"), Description("End of the working day.")]
    public TimeSpan WorkDayEnd
    {
        get => _workEnd;
        set
        {
            _workEnd = Clamp(value);
            if (_workEnd <= _workStart)
            {
                _workStart = _workEnd - TimeSpan.FromHours(1);
            }

            Relayout();
        }
    }

    private bool ShouldSerializeWorkDayEnd() => _workEnd != TimeSpan.FromHours(17);
    private void ResetWorkDayEnd() => WorkDayEnd = TimeSpan.FromHours(17);

    private static TimeSpan Clamp(TimeSpan t) => TimeSpan.FromMinutes(Math.Clamp(Math.Round(t.TotalMinutes / 30) * 30, 0, 24 * 60));

    [Category("Behavior"), DefaultValue(WeekDays.WorkDays), Description("Working days: the Work week view shows these, other days are shaded.")]
    public WeekDays WorkDays
    {
        get => _workDays;
        set
        {
            _workDays = value == WeekDays.None ? WeekDays.WorkDays : value;
            RangeChanged();
        }
    }

    [Category("Behavior"), DefaultValue(Day.Default), Description("Default = the current culture.")]
    public Day FirstDayOfWeek
    {
        get => _firstDay;
        set
        {
            _firstDay = value;
            RangeChanged();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Day / week views show only the working hours.")]
    public bool ShowWorkHoursOnly
    {
        get => _workHoursOnly;
        set
        {
            _workHoursOnly = value;
            _scrollY = 0;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true), Description("The bar with Today, ‹ ›, the date range and the view switcher.")]
    public bool ShowNavigationBar
    {
        get => _showNav;
        set
        {
            _showNav = value;
            Relayout();
        }
    }

    [Category("Appearance"), DefaultValue(true)]
    public bool ShowCurrentTime
    {
        get => _showCurrentTime;
        set
        {
            _showCurrentTime = value;
            Invalidate();
        }
    }

    [Category("Behavior"), DefaultValue(false), Description("Day / week views show one column per visible resource (the timeline always has a row per resource).")]
    public bool GroupByResource
    {
        get => _groupByResource;
        set
        {
            _groupByResource = value;
            Relayout();
        }
    }

    [Category("Behavior"), DefaultValue(7), Description("Days shown by the Timeline view.")]
    public int TimelineDays
    {
        get => _timelineDays;
        set
        {
            _timelineDays = Math.Clamp(value, 1, 62);
            RangeChanged();
        }
    }

    [Category("Behavior"), DefaultValue(14), Description("Days covered by the Agenda view.")]
    public int AgendaDays
    {
        get => _agendaDays;
        set
        {
            _agendaDays = Math.Clamp(value, 1, 366);
            RangeChanged();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Double-click / Enter opens the editor; Delete removes.")]
    public bool AllowEdit
    {
        get => _allowEdit;
        set => _allowEdit = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Drag to move, resize (edges) or copy (Ctrl).")]
    public bool AllowDrag
    {
        get => _allowDrag;
        set => _allowDrag = value;
    }

    [Category("Behavior"), DefaultValue(true), Description("Double-click or type over empty time to create appointments.")]
    public bool AllowCreate
    {
        get => _allowCreate;
        set => _allowCreate = value;
    }

    /// <summary>
    /// Names of the 8 label colors, separated by ';' (the colors are the validated chart palette, in order).
    /// </summary>
    [Category("Appearance"), DefaultValue("Work;Personal;Important;Travel;Family;Vacation;Birthday;Other"), Localizable(true)]
    public string LabelNames
    {
        get => _labelNames;
        set
        {
            _labelNames = value ?? "";
            Invalidate();
        }
    }

    public string GetLabelName(int slot)
    {
        var names = _labelNames.Split(';');
        return slot >= 0 && slot < names.Length && names[slot].Trim().Length > 0 ? names[slot].Trim() : $"Label {slot + 1}";
    }

    /// <summary>
    /// The color of a label slot in the current theme (light or dark step of the chart palette).
    /// </summary>
    public Color GetLabelColor(int slot) => slot < 0
        ? ColorUtil.Blend(Theme.Window, Theme.Text, 0.45f)
        : ChartPalette.Series(slot, Theme.IsDark);

    /// <summary>
    /// A calendar that follows and drives this scheduler: picking a day there shows it here, the visible range is
    /// highlighted there as a selection, and days with appointments are bold.
    /// </summary>
    [Category("Behavior"), DefaultValue(null)]
    public XCalendar? DateNavigator
    {
        get => _navigator;
        set
        {
            if (_navigator == value)
            {
                return;
            }

            if (_navigator != null)
            {
                _navigator.DateClicked -= NavigatorDateClicked;
                _navigator.DisplayMonthChanged -= NavigatorMonthChanged;
            }

            _navigator = value;
            if (_navigator != null)
            {
                _navigator.DateClicked += NavigatorDateClicked;
                _navigator.DisplayMonthChanged += NavigatorMonthChanged;
                SyncNavigator();
            }
        }
    }

    private void NavigatorDateClicked(object? s, DateTime d) => SelectedDate = d;
    private void NavigatorMonthChanged(object? s, EventArgs e) => HighlightNavigator();

    #endregion

    #region Visible range

    internal DayOfWeek WeekStartDay => _firstDay == Day.Default
        ? CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek
        : (DayOfWeek)(((int)_firstDay + 1) % 7);

    private DateTime WeekStartOf(DateTime d) => d.Date.AddDays(-(((int)d.DayOfWeek - (int)WeekStartDay + 7) % 7));

    /// <summary>
    /// The days shown as columns by the day / week views (or the days of the timeline).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<DateTime> VisibleDays
    {
        get
        {
            switch (_view)
            {
                case SchedulerView.Day:
                    return [_date];
                case SchedulerView.Week:
                    {
                        var s = WeekStartOf(_date);
                        return Enumerable.Range(0, 7).Select(i => s.AddDays(i)).ToList();
                    }

                case SchedulerView.WorkWeek:
                    {
                        var s = WeekStartOf(_date);
                        var l = Enumerable
                            .Range(0, 7)
                            .Select(i => s.AddDays(i))
                            .Where(d => RecurrenceRule.Has(_workDays, d.DayOfWeek))
                            .ToList();
                        return l.Count > 0 ? l : [_date];
                    }

                case SchedulerView.Timeline:
                    return Enumerable.Range(0, _timelineDays).Select(i => _date.AddDays(i)).ToList();
                case SchedulerView.Agenda:
                    return Enumerable.Range(0, _agendaDays).Select(i => _date.AddDays(i)).ToList();
                case SchedulerView.Year:
                    {
                        var y = new DateTime(_date.Year, 1, 1);
                        return Enumerable.Range(0, (y.AddYears(1) - y).Days).Select(i => y.AddDays(i)).ToList();
                    }

                default:
                    {
                        var (s, e) = MonthGridRange();
                        return Enumerable.Range(0, (e - s).Days).Select(i => s.AddDays(i)).ToList();
                    }
            }
        }
    }

    /// <summary>
    /// Start of the visible range (inclusive).
    /// </summary>
    [Browsable(false)]
    public DateTime VisibleStart => VisibleDays[0];

    /// <summary>
    /// End of the visible range (exclusive).
    /// </summary>
    [Browsable(false)]
    public DateTime VisibleEnd => VisibleDays[^1].AddDays(1);

    private (DateTime Start, DateTime End) MonthGridRange()
    {
        var first = new DateTime(_date.Year, _date.Month, 1);
        var start = WeekStartOf(first);
        var last = first.AddMonths(1);
        int weeks = (int)Math.Ceiling((last - start).TotalDays / 7);
        return (start, start.AddDays(Math.Max(5, weeks) * 7));
    }

    /// <summary>
    /// Moves one period (day, week, month, timeline span) forward (+1) or back (-1).
    /// </summary>
    public void Navigate(int direction)
    {
        SelectedDate = _view switch
        {
            SchedulerView.Day => _date.AddDays(direction),
            SchedulerView.Month => new DateTime(_date.Year, _date.Month, 1).AddMonths(direction),
            SchedulerView.Year => _date.AddYears(direction),
            SchedulerView.Timeline => _date.AddDays(direction * _timelineDays),
            SchedulerView.Agenda => _date.AddDays(direction * _agendaDays),
            _ => _date.AddDays(7 * direction),
        };
    }

    public void GoToToday() => SelectedDate = ZoneToday;

    /// <summary>
    /// Shows a date (and in the day / week views scrolls a time of day into view).
    /// </summary>
    public void GoToDate(DateTime date, bool scrollToTime = false)
    {
        SelectedDate = date.Date;
        if (scrollToTime && _view is SchedulerView.Day or SchedulerView.WorkWeek or SchedulerView.Week)
        {
            ScrollToTime(date.TimeOfDay);
        }
    }

    /// <summary>
    /// "November 10 – 16, 2026", "November 2026", "Monday, November 10, 2026"…
    /// </summary>
    [Browsable(false)]
    public string RangeTitle
    {
        get
        {
            var ci = CultureInfo.CurrentCulture;
            var days = VisibleDays;
            DateTime a = days[0];
            DateTime b = days[^1];
            if (_view == SchedulerView.Month)
            {
                return _date.ToString("Y", ci);
            }

            if (_view == SchedulerView.Year)
            {
                return _date.Year.ToString(ci);
            }

            if (a == b)
            {
                return a.ToString("D", ci);
            }

            string md = ci.DateTimeFormat.MonthDayPattern;
            if (a.Year != b.Year)
            {
                return $"{a.ToString("d MMM yyyy", ci)} – {b.ToString("d MMM yyyy", ci)}";
            }

            if (a.Month != b.Month)
            {
                return $"{a.ToString(md, ci)} – {b.ToString(md, ci)}, {b.Year}";
            }

            bool monthFirst = md.TrimStart().StartsWith('M');
            return monthFirst
                ? $"{a.ToString("MMMM", ci)} {a.Day} – {b.Day}, {b.Year}"
                : $"{a.Day} – {b.Day} {b.ToString("MMMM yyyy", ci)}";
        }
    }

    private void RangeChanged()
    {
        Relayout();
        SyncNavigator();
        VisibleRangeChanged?.Invoke(this, EventArgs.Empty);
    }

    private void SyncNavigator()
    {
        if (_navigator == null)
        {
            return;
        }

        var days = VisibleDays;
        if (_view == SchedulerView.Month)
        {
            _navigator.SetSelection(
                new DateTime(_date.Year, _date.Month, 1),
                new DateTime(_date.Year, _date.Month, 1).AddMonths(1).AddDays(-1));
        }
        else
        {
            _navigator.SetSelection(days[0], days[^1]);
        }

        HighlightNavigator();
    }

    private void HighlightNavigator()
    {
        if (_navigator == null)
        {
            return;
        }

        var m = _navigator.DisplayMonth;
        var from = m.AddDays(-7);
        var to = m.AddMonths(1).AddDays(14);
        _navigator.HighlightedDates = GetOccurrences(from, to).SelectMany(o => DaysOf(o)).Distinct().ToArray();
    }

    private static IEnumerable<DateTime> DaysOf(AppointmentOccurrence o)
    {
        var end = o.End > o.Start ? o.End.AddTicks(-1) : o.Start;
        for (var d = o.Start.Date; d <= end.Date; d = d.AddDays(1))
        {
            yield return d;
        }
    }

    #endregion

    #region Data

    internal void OnAppointmentChanged(XAppointment a)
    {
        Relayout();
        HighlightNavigatorLater();
    }

    internal void OnAppointmentsChanged()
    {
        Relayout();
        HighlightNavigatorLater();
        if (IsHandleCreated)
        {
            ScheduleReminderCheck();
        }
    }

    internal void OnResourcesChanged() => Relayout();

    internal void OnAppointmentRemoved(XAppointment? a)
    {
        if (a == null || _selAppt == a)
        {
            bool had = _selAppt != null;
            _selAppt = null;
            _selOcc = null;
            if (had)
            {
                SelectionChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        Relayout();
        HighlightNavigatorLater();
    }

    private bool _highlightQueued;

    private void HighlightNavigatorLater()
    {
        if (_navigator == null || _highlightQueued)
        {
            return;
        }

        if (!IsHandleCreated)
        {
            HighlightNavigator();
            return;
        }

        _highlightQueued = true;
        BeginInvoke(() =>
        {
            _highlightQueued = false;
            HighlightNavigator();
        });
    }

    /// <summary>
    /// Every occurrence overlapping [from, to), in start order (hidden resources' appointments excluded).
    /// </summary>
    public List<AppointmentOccurrence> GetOccurrences(DateTime from, DateTime to)
    {
        var hidden = Resources.Where(r => !r.Visible).Select(r => r.Id).ToList();
        var list = new List<AppointmentOccurrence>();
        foreach (var a in Appointments)
        {
            if (a.ResourceId != null && hidden.Any(h => Equals(h, a.ResourceId)))
            {
                continue;
            }

            foreach (var o in OccurrencesOf(a, from, to))
            {
                list.Add(_dragPreview != null
                    && o.Appointment == _dragPreview.Value.Source.Appointment
                    && o.OriginalStart == _dragPreview.Value.Source.OriginalStart
                    && !_dragPreview.Value.Copy
                    ? o with
                    {
                        Start = _dragPreview.Value.Start,
                        End = _dragPreview.Value.End
                    } : o);
            }
        }

        if (_dragPreview is { Copy: true } dp)
        {
            list.Add(dp.Source with
            {
                Start = dp.Start,
                End = dp.End
            });
        }

        list.Sort((x, y) => x.Start != y.Start ? x.Start.CompareTo(y.Start) : y.End.CompareTo(x.End));
        return list;
    }

    /// <summary>
    /// Resource an occurrence is shown under (the drag preview's target resource while dragging).
    /// </summary>
    private object? ResourceOf(AppointmentOccurrence o) =>
        _dragPreview is { } dp && o.Appointment == dp.Source.Appointment && o.OriginalStart == dp.Source.OriginalStart
            ? dp.ResourceId
            : o.Appointment.ResourceId;

    private IReadOnlyList<XResource> VisibleResources => Resources.Where(r => r.Visible).ToList();

    private int ResourceSlot(XResource r) => r.ColorSlot >= 0 ? r.ColorSlot : Math.Max(0, Resources.IndexOf(r)) % ChartPalette.SlotCount;

    /// <summary>
    /// Adds an appointment through AppointmentAdding / AppointmentAdded (returns false when cancelled).
    /// </summary>
    public bool AddAppointment(XAppointment a)
    {
        var args = new AppointmentCancelEventArgs(a, null);
        AppointmentAdding?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        Appointments.Add(a);
        SelectAppointment(a, null);
        AppointmentAdded?.Invoke(this, new AppointmentEventArgs(a, null));
        return true;
    }

    /// <summary>
    /// Deletes an appointment, or with <paramref name="occurrence"/> just that instance of a series (added to its
    /// Exceptions). Raises AppointmentDeleting; returns false when cancelled or locked.
    /// </summary>
    public bool DeleteAppointment(XAppointment a, AppointmentOccurrence? occurrence = null)
    {
        if (a.Locked)
        {
            return false;
        }

        var args = new AppointmentCancelEventArgs(a, occurrence);
        AppointmentDeleting?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        if (occurrence is { IsRecurring: true })
        {
            a.Exceptions.Add(occurrence.OriginalStart);
            OnAppointmentChanged(a);
            if (_selAppt == a)
            {
                ClearSelection();
            }
        }
        else
        {
            Appointments.Remove(a);
        }

        return true;
    }

    /// <summary>
    /// Turns one occurrence of a series into its own appointment (the series skips that date) and returns it.
    /// Plain appointments are returned unchanged.
    /// </summary>
    public XAppointment DetachOccurrence(AppointmentOccurrence occurrence)
    {
        var a = occurrence.Appointment;
        if (!occurrence.IsRecurring)
        {
            return a;
        }

        var copy = a.Clone();
        copy.Recurrence = null;
        copy.Exceptions.Clear();
        var cs = FromDisplayTime(a, occurrence.Start);
        copy.SetTimes(cs, cs + a.Duration);
        a.Exceptions.Add(occurrence.OriginalStart);
        Appointments.Add(copy);
        return copy;
    }

    public string ExportICalendar() => ICalendar.Export(Appointments);

    private string _appointmentData = "";

    /// <summary>
    /// Appointments designed in Visual Studio (smart tag: Edit appointments…), as iCalendar text. Setting it loads them.
    /// </summary>
    [Browsable(false), EditorBrowsable(EditorBrowsableState.Advanced), Localizable(true), DefaultValue("")]
    public string AppointmentData
    {
        get => _appointmentData;
        set
        {
            _appointmentData = value ?? "";
            Appointments.Clear();
            if (_appointmentData.Length > 0)
            {
                Appointments.AddRange(ICalendar.Import(_appointmentData));
            }
        }
    }

    /// <summary>
    /// Adds the events of an .ics document (returns how many were added; existing Ids are updated instead).
    /// </summary>
    public int ImportICalendar(string ics)
    {
        int added = 0;
        var items = ICalendar.Import(ics);
        var fresh = new List<XAppointment>();
        foreach (var a in items)
        {
            if (Appointments.Find(a.Id) is { } existing)
            {
                existing.CopyFrom(a);
            }
            else
            {
                fresh.Add(a);
                added++;
            }
        }

        Appointments.AddRange(fresh);
        return added;
    }

    #endregion

    #region Selection

    private DateTime? _selStart;

    private DateTime? _selEnd;
    private object? _selResource;
    private bool _selAllDay;
    private XAppointment? _selAppt;
    private DateTime? _selOcc; // OriginalStart of the selected occurrence

    /// <summary>
    /// Start of the selected time range (null when nothing / an appointment is selected).
    /// </summary>
    [Browsable(false)]
    public DateTime? SelectionStart => _selStart;

    [Browsable(false)]
    public DateTime? SelectionEnd => _selEnd;

    /// <summary>
    /// Resource of the selected time range (when grouped by resource / in the timeline).
    /// </summary>
    [Browsable(false)]
    public object? SelectionResourceId => _selResource;

    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public XAppointment? SelectedAppointment
    {
        get => _selAppt;
        set => SelectAppointment(value, null);
    }

    /// <summary>
    /// The selected occurrence (for a series: the instance that was clicked).
    /// </summary>
    [Browsable(false)]
    public AppointmentOccurrence? SelectedOccurrence
    {
        get
        {
            if (_selAppt == null)
            {
                return null;
            }

            if (_selOcc is DateTime os && _selAppt.IsRecurring)
            {
                return OccurrencesOf(
                    _selAppt,
                    os.AddDays(-2),
                    os.AddDays(2) + _selAppt.Duration).FirstOrDefault(o => o.OriginalStart == os);
            }

            return OccurrencesOf(_selAppt, DateTime.MinValue.AddDays(2), DateTime.MaxValue.AddDays(-2)).FirstOrDefault();
        }
    }

    public void SelectAppointment(XAppointment? a, AppointmentOccurrence? occurrence)
    {
        if (_selAppt == a && _selOcc == occurrence?.OriginalStart && _selStart == null)
        {
            return;
        }

        _selAppt = a;
        _selOcc = a?.IsRecurring == true ? occurrence?.OriginalStart : null;
        _selStart = _selEnd = null;
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Selects a time range (and resource), as dragging across empty slots does.
    /// </summary>
    public void SelectTimeRange(DateTime start, DateTime end, object? resourceId = null, bool allDay = false)
    {
        if (end < start)
        {
            (start, end) = (end, start);
        }

        _selAppt = null;
        _selOcc = null;
        _selStart = start;
        _selEnd = end;
        _selResource = resourceId;
        _selAllDay = allDay;
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSelection()
    {
        if (_selAppt == null && _selStart == null)
        {
            return;
        }

        _selAppt = null;
        _selOcc = null;
        _selStart = _selEnd = null;
        Invalidate();
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private bool IsSelected(AppointmentOccurrence o) => o.Appointment == _selAppt
        && (!o.IsRecurring || _selOcc == null || _selOcc == o.OriginalStart);

    #endregion
    #region Layout plumbing

    private readonly List<ApptBox> _boxes = [];

    private int _scrollY;
    private bool _scrollInit;

    private void Relayout()
    {
        _dirty = true;
        Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Relayout();
    }

    protected override void OnFontChanged(EventArgs e)
    {
        base.OnFontChanged(e);
        Relayout();
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        Relayout();
    }

    private int NavH => _showNav ? S(48) : 0;
    private Rectangle ContentRect => Rectangle.FromLTRB(0, NavH, Width, Height);

    private void EnsureLayout()
    {
        if (!_dirty)
        {
            return;
        }

        _dirty = false;
        _boxes.Clear();
        LayoutNavBar();
        switch (_view)
        {
            case SchedulerView.Month:
                LayoutMonth();
                break;
            case SchedulerView.Timeline:
                LayoutTimeline();
                break;
            case SchedulerView.Agenda:
                LayoutAgenda();
                break;
            case SchedulerView.Year:
                LayoutYear();
                break;
            default:
                LayoutDays();
                break;
        }
    }

    private void SetScroll(int y)
    {
        int max = Math.Max(0, _vbar.Maximum - _vbar.LargeChange);
        y = Math.Clamp(y, 0, max);
        if (y == _scrollY)
        {
            return;
        }

        _scrollY = y;
        if (_vbar.Value != y)
        {
            _vbar.Value = y;
        }

        CancelInline();
        Relayout();
    }

    /// <summary>
    /// Shows the vertical scroll bar over a region when content is taller than the viewport.
    /// </summary>
    private void ConfigureScroll(Rectangle region, int contentH)
    {
        bool need = contentH > region.Height;
        _vbar.Visible = need;
        if (!need)
        {
            _scrollY = 0;
            return;
        }

        _vbar.SetBounds(Width - S(12), region.Top, S(12), region.Height);
        _vbar.Maximum = contentH;
        _vbar.LargeChange = Math.Max(1, region.Height);
        _vbar.SmallChange = S(_slotHeight);
        _scrollY = Math.Clamp(_scrollY, 0, contentH - region.Height);
        _vbar.Value = _scrollY;
    }

    private int ScrollBarW => _vbar.Visible ? S(12) : 0;

    /// <summary>
    /// Label / formatting color for an occurrence.
    /// </summary>
    private (Color Color, string Glyph) Style(AppointmentOccurrence o)
    {
        var c = GetLabelColor(o.Appointment.Label);
        if (AppointmentFormatting == null)
        {
            return (c, "");
        }

        var e = new AppointmentFormattingEventArgs(o, c);
        AppointmentFormatting(this, e);
        return (e.Color, e.Glyph);
    }

    private ApptBox? BoxAt(Point p)
    {
        EnsureLayout();
        for (int i = _boxes.Count - 1; i >= 0; i--)
        {
            if (_boxes[i].Bounds.Contains(p))
            {
                return _boxes[i];
            }
        }

        return null;
    }

    #endregion
    #region Navigation bar
    private readonly List<(NavPart Part, SchedulerView View, Rectangle Bounds, string Text)> _navParts = [];

    private (NavPart Part, SchedulerView View) _navHot;
    private (NavPart Part, SchedulerView View) _navDown;

    private static readonly (SchedulerView View, string Text)[] s_viewNames =
        [
            (SchedulerView.Day, "Day"),
            (SchedulerView.WorkWeek, "Work week"),
            (SchedulerView.Week, "Week"),
            (SchedulerView.Month, "Month"),
            (SchedulerView.Timeline, "Timeline"),
            (SchedulerView.Agenda, "Agenda"),
            (SchedulerView.Year, "Year")];

    private void LayoutNavBar()
    {
        _navParts.Clear();
        if (!_showNav)
        {
            return;
        }

        int h = NavH;
        int y = S(8);
        int bh = h - S(16);
        int x = S(10);
        int todayW = TextRenderer.MeasureText("Today", Font).Width + S(24);
        _navParts.Add((NavPart.Today, default, new Rectangle(x, y, todayW, bh), "Today"));
        x += todayW + S(8);
        _navParts.Add((NavPart.Prev, default, new Rectangle(x, y, bh, bh), ""));
        x += bh + S(2);
        _navParts.Add((NavPart.Next, default, new Rectangle(x, y, bh, bh), ""));
        x += bh + S(10);
        // view switcher from the right; drop it when there's no room
        int right = Width - S(10);
        var names = s_viewNames.Select(v => (v.View, v.Text, W: TextRenderer.MeasureText(v.Text, Font).Width + S(22))).ToList();
        int total = names.Sum(n => n.W);
        using var title = new Font(Font.FontFamily, Font.Size * 1.25f, FontStyle.Bold);
        int titleW = TextRenderer.MeasureText(RangeTitle, title).Width + S(12);
        if (x + titleW + total + S(16) <= right)
        {
            int vx = right - total;
            foreach (var n in names)
            {
                _navParts.Add((NavPart.View, n.View, new Rectangle(vx, y, n.W, bh), n.Text));
                vx += n.W;
            }

            right -= total + S(16);
        }

        _navParts.Add((NavPart.Title, default, new Rectangle(x, y, Math.Max(0, Math.Min(titleW, right - x)), bh), RangeTitle));
    }

    private void PaintNavBar(Graphics g, XTheme t)
    {
        if (!_showNav)
        {
            return;
        }

        var bar = new Rectangle(0, 0, Width, NavH);
        using (var p = new Pen(ColorUtil.WithAlpha(t.Text, 30)))
        {
            g.DrawLine(p, 0, bar.Bottom - 1, Width, bar.Bottom - 1);
        }

        using var titleFont = new Font(Font.FontFamily, Font.Size * 1.25f, FontStyle.Bold);
        var views = _navParts.Where(n => n.Part == NavPart.View).ToList();
        if (views.Count > 0)
        {
            var seg = Rectangle.Union(views[0].Bounds, views[^1].Bounds);
            Painter.DrawShape(g, ColorUtil.WithAlpha(t.Text, 40), S(1f), seg, S(6f), CornerShape);
        }

        foreach (var (part, view, r, text) in _navParts)
        {
            bool hot = _navHot.Part == part && (part != NavPart.View || _navHot.View == view);
            bool down = hot && _navDown.Part == part && (part != NavPart.View || _navDown.View == view);
            switch (part)
            {
                case NavPart.Today:
                    Painter.DrawShape(g, ColorUtil.WithAlpha(t.Text, 50), S(1f), r, S(6f), CornerShape);
                    if (hot)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, down ? 30 : 16), r, S(6f), CornerShape);
                    }

                    DrawText(g, text, Font, r, t.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    break;
                case NavPart.Prev or NavPart.Next:
                    if (hot)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, down ? 30 : 16), r, S(6f), CornerShape);
                    }

                    Painter.Chevron(g, t.Text, r, S(8f), part == NavPart.Prev ? ArrowDirection.Left : ArrowDirection.Right, S(1.5f));
                    break;
                case NavPart.Title:
                    if (hot)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, down ? 30 : 16), r, S(6f), CornerShape);
                    }

                    DrawText(
                        g,
                        text,
                        titleFont,
                        Rectangle.Inflate(r, -S(6), 0),
                        t.Text,
                        TextFormatFlags.Left
                            | TextFormatFlags.VerticalCenter
                            | TextFormatFlags.EndEllipsis
                            | TextFormatFlags.SingleLine
                            | TextFormatFlags.NoPrefix);
                    break;
                case NavPart.View:
                    bool sel = view == _view;
                    var inner = Rectangle.Inflate(r, -S(2), -S(2));
                    if (sel)
                    {
                        Painter.FillShape(g, t.Accent, inner, S(5f), CornerShape);
                    }
                    else if (hot)
                    {
                        Painter.FillShape(g, ColorUtil.WithAlpha(t.Text, down ? 30 : 16), inner, S(5f), CornerShape);
                    }

                    DrawText(
                        g,
                        text,
                        Font,
                        r,
                        sel ? t.AccentText : t.Text,
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
                    break;
            }
        }
    }

    private (NavPart, SchedulerView) NavHit(Point p)
    {
        foreach (var n in _navParts)
        {
            if (n.Bounds.Contains(p))
            {
                return (n.Part, n.View);
            }
        }

        return (NavPart.None, default);
    }

    private void NavClick(NavPart part, SchedulerView view)
    {
        switch (part)
        {
            case NavPart.Today:
                GoToToday();
                break;
            case NavPart.Prev:
                Navigate(-1);
                break;
            case NavPart.Next:
                Navigate(1);
                break;
            case NavPart.View:
                View = view;
                break;
            case NavPart.Title:
                ShowDatePopup();
                break;
        }
    }

    /// <summary>
    /// Clicking the title drops down a month calendar to jump to any date.
    /// </summary>
    private void ShowDatePopup()
    {
        var r = _navParts.FirstOrDefault(n => n.Part == NavPart.Title).Bounds;
        var cal = new XCalendar
        {
            Size = new Size(S(290), S(310)),
            SelectedDate = _date,
            DisplayMonth = _date
        };
        var host = new ToolStripDropDown
        {
            Padding = Padding.Empty,
            AutoClose = true,
            DropShadowEnabled = true,
            BackColor = Theme.Window
        };
        var ch = new ToolStripControlHost(cal)
        {
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            AutoSize = false,
            Size = cal.Size
        };
        host.Items.Add(ch);
        cal.DateClicked += (_, d) =>
        {
            host.Close();
            SelectedDate = d;
        };
        host.Closed += (_, _) => BeginInvoke(host.Dispose);
        host.Show(this, new Point(r.Left, r.Bottom + S(2)));
        cal.Focus();
    }

    #endregion

    #region Paint

    protected override void PaintControl(PaintEventArgs e)
    {
        EnsureLayout();
        var g = e.Graphics;
        var t = Theme;
        using (var b = new SolidBrush(Surface))
        {
            g.FillRectangle(b, ClientRectangle);
        }

        PaintNavBar(g, t);
        var state = g.Save();
        g.SetClip(ContentRect);
        switch (_view)
        {
            case SchedulerView.Month:
                PaintMonth(g, t);
                break;
            case SchedulerView.Timeline:
                PaintTimeline(g, t);
                break;
            case SchedulerView.Agenda:
                PaintAgenda(g, t);
                break;
            case SchedulerView.Year:
                PaintYear(g, t);
                break;
            default:
                PaintDays(g, t);
                break;
        }

        g.Restore(state);
    }

    /// <summary>
    /// Light themes draw on the white surface (label colors were validated there); dark ones on the window color.
    /// </summary>
    private Color Surface => BackColor.A == 255 && BackColor != SystemColors.Control ? BackColor : ChartPalette.Surface(Theme);

    private Color GridLine => ColorUtil.Blend(Surface, Theme.Text, Theme.IsDark ? 0.13f : 0.11f);
    private Color GridLineSoft => ColorUtil.Blend(Surface, Theme.Text, Theme.IsDark ? 0.07f : 0.055f);
    private Color OffHours => ColorUtil.Blend(Surface, Theme.Text, Theme.IsDark ? 0.035f : 0.03f);

    /// <summary>
    /// Tinted fill for an appointment: the label color mixed into the surface (text stays in text colors).
    /// </summary>
    private Color Tint(Color c, bool selected) => ColorUtil.Blend(
        Surface,
        c,
        Theme.IsDark ? (selected ? 0.55f : 0.38f) : (selected ? 0.40f : 0.24f));

    /// <summary>
    /// One appointment: tinted rounded block with a status stripe, subject (bold), time and location.
    /// </summary>
    private void PaintBox(Graphics g, XTheme t, ApptBox box)
    {
        var o = box.Occ;
        var r = box.Bounds;
        if (r.Width < S(4) || r.Height < S(4))
        {
            return;
        }

        bool sel = IsSelected(o);
        bool ghost = _dragPreview is { } dp
            && o.Appointment == dp.Source.Appointment
            && (dp.Copy ? o.Start == dp.Start && o.OriginalStart == dp.Source.OriginalStart : o.OriginalStart == dp.Source.OriginalStart);
        var (color, glyph) = Style(o);
        var a = o.Appointment;
        float rad = S(4f);

        if (box.Style == BoxStyle.Line)
        {
            if (sel)
            {
                Painter.FillShape(g, Tint(color, false), r, rad, CornerShape);
            }

            int dot = S(8);
            using (var b = new SolidBrush(color))
            {
                g.FillEllipse(b, r.Left + S(4), r.Top + (r.Height - dot) / 2, dot, dot);
            }

            string time = a.AllDay ? "" : o.Start.ToString("t", CultureInfo.CurrentCulture) + " ";
            var tr = Rectangle.FromLTRB(r.Left + S(16), r.Top, r.Right - S(2), r.Bottom);
            int tw = time.Length == 0 ? 0 : TextRenderer.MeasureText(g, time, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            if (tw > 0)
            {
                DrawText(
                    g,
                    time,
                    Font,
                    tr,
                    t.TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
            }

            DrawText(
                g,
                a.Subject,
                Font,
                Rectangle.FromLTRB(tr.Left + tw, tr.Top, tr.Right, tr.Bottom),
                t.Text,
                TextFormatFlags.Left
                    | TextFormatFlags.VerticalCenter
                    | TextFormatFlags.EndEllipsis
                    | TextFormatFlags.NoPadding
                    | TextFormatFlags.SingleLine
                    | TextFormatFlags.NoPrefix);
            if (sel)
            {
                Painter.DrawShape(g, t.Text, S(1.5f), r, rad, CornerShape);
            }

            return;
        }

        var fill = Tint(color, sel);
        if (ghost)
        {
            fill = ColorUtil.WithAlpha(fill, 200);
        }

        Painter.FillShape(g, fill, r, rad, CornerShape);
        // status stripe along the leading edge
        int sw = S(4);
        var stripe = box.Style == BoxStyle.Bar && !box.ContinuesBefore || box.Style == BoxStyle.Block
            ? new Rectangle(r.Left, r.Top, sw, r.Height)
            : Rectangle.Empty;
        if (!stripe.IsEmpty)
        {
            var st = g.Save();
            using (var clip = Painter.RoundRect(r, rad))
            {
                g.SetClip(clip, System.Drawing.Drawing2D.CombineMode.Intersect);
            }

            switch (a.Status)
            {
                case AppointmentStatus.Free:
                    using (var b = new SolidBrush(Surface))
                    {
                        g.FillRectangle(b, stripe);
                    }

                    using (var p = new Pen(color, S(1.5f)))
                    {
                        g.DrawRectangle(p, stripe.Left + S(1), stripe.Top, stripe.Width - S(2), stripe.Height);
                    }

                    break;
                case AppointmentStatus.Tentative:
                    using (var hb = new System.Drawing.Drawing2D.HatchBrush(
                        System.Drawing.Drawing2D.HatchStyle.WideUpwardDiagonal,
                        color,
                        Surface))
                    {
                        g.FillRectangle(hb, stripe);
                    }

                    break;
                case AppointmentStatus.WorkingElsewhere:
                    using (var hb = new System.Drawing.Drawing2D.HatchBrush(
                        System.Drawing.Drawing2D.HatchStyle.LargeConfetti,
                        color,
                        Surface))
                    {
                        g.FillRectangle(hb, stripe);
                    }

                    break;
                case AppointmentStatus.OutOfOffice:
                    using (var b = new SolidBrush(ColorUtil.Blend(color, t.Text, 0.35f)))
                    {
                        g.FillRectangle(b, stripe);
                    }

                    break;
                default:
                    using (var b = new SolidBrush(color))
                    {
                        g.FillRectangle(b, stripe);
                    }

                    break;
            }

            g.Restore(st);
        }

        var text = Rectangle.FromLTRB(r.Left + sw + S(5), r.Top + S(2), r.Right - S(4), r.Bottom - S(2));
        var flags = TextFormatFlags.Left
            | TextFormatFlags.NoPadding
            | TextFormatFlags.NoPrefix
            | TextFormatFlags.EndEllipsis
            | TextFormatFlags.SingleLine;
        using var bold = new Font(Font, FontStyle.Bold);
        int lineH = Font.Height;
        string icons = (o.IsRecurring ? "" : "") + (a.Locked ? "" : "") + (HasOwnZone(a) ? "\uE774" : "") + glyph;
        int iconW = 0;
        if (icons.Length > 0 && text.Width > S(40))
        {
            var iconFont = Navigation.GlyphPainter.GetFont(Font.Height * 0.8f);
            iconW = TextRenderer.MeasureText(g, icons, iconFont, Size.Empty, TextFormatFlags.NoPadding).Width + S(4);
            DrawText(
                g,
                icons,
                iconFont,
                new Rectangle(
                    text.Right - iconW,
                    text.Top + (box.Style == BoxStyle.Bar ? 0 : S(1)),
                    iconW,
                    box.Style == BoxStyle.Bar ? text.Height : lineH),
                t.TextMuted,
                TextFormatFlags.Right
                    | (box.Style == BoxStyle.Bar ? TextFormatFlags.VerticalCenter : TextFormatFlags.Top)
                    | TextFormatFlags.NoPadding);
        }

        if (box.Style == BoxStyle.Bar || text.Height < lineH * 2)
        {
            // one line: (time) subject · location
            // bars (all-day / timeline) lead with the time; short blocks lead with the subject and add the time after it
            bool timeFirst = box.Style == BoxStyle.Bar && !o.IsLong && !a.AllDay && r.Width >= S(170);
            string time = timeFirst ? o.Start.ToString("t", CultureInfo.CurrentCulture) + "  " : "";
            var line = Rectangle.FromLTRB(text.Left + (box.ContinuesBefore ? S(10) : 0), r.Top, text.Right - iconW, r.Bottom);
            if (box.ContinuesBefore)
            {
                Painter.Chevron(g, t.TextMuted, new RectangleF(r.Left + S(2), r.Top, S(10), r.Height), S(5f), ArrowDirection.Left, S(1.2f));
            }

            if (box.ContinuesAfter)
            {
                Painter.Chevron(
                    g,
                    t.TextMuted,
                    new RectangleF(r.Right - S(12), r.Top, S(10), r.Height),
                    S(5f),
                    ArrowDirection.Right,
                    S(1.2f));
            }

            if (box.ContinuesAfter)
            {
                line.Width -= S(10);
            }

            int tw = time.Length == 0 ? 0 : TextRenderer.MeasureText(g, time, Font, Size.Empty, TextFormatFlags.NoPadding).Width;
            if (tw > 0)
            {
                DrawText(g, time, Font, line, t.TextMuted, flags | TextFormatFlags.VerticalCenter);
            }

            var sline = Rectangle.FromLTRB(line.Left + tw, line.Top, line.Right, line.Bottom);
            DrawText(g, a.Subject, bold, sline, t.Text, flags | TextFormatFlags.VerticalCenter);
            int sw2 = TextRenderer.MeasureText(g, a.Subject, bold, Size.Empty, TextFormatFlags.NoPadding).Width;
            string extra = box.Style == BoxStyle.Block
                ? "  " + o.Start.ToString("t", CultureInfo.CurrentCulture) + (a.Location.Length > 0 ? "  " + a.Location : "")
                : a.Location.Length > 0 ? "  " + a.Location : "";
            if (extra.Length > 0 && sw2 + S(20) < sline.Width)
            {
                DrawText(
                    g,
                    extra,
                    Font,
                    Rectangle.FromLTRB(sline.Left + sw2, line.Top, line.Right, line.Bottom),
                    t.TextMuted,
                    flags | TextFormatFlags.VerticalCenter);
            }
        }
        else
        {
            var sr = new Rectangle(text.Left, text.Top + S(1), text.Width - iconW, lineH);
            DrawText(g, a.Subject, bold, sr, t.Text, flags);
            int y = sr.Bottom;
            string times = $"{o.Start.ToString("t", CultureInfo.CurrentCulture)} – {o.End.ToString("t", CultureInfo.CurrentCulture)}";
            if (y + lineH <= text.Bottom)
            {
                DrawText(g, times, Font, new Rectangle(text.Left, y, text.Width, lineH), t.TextMuted, flags);
                y += lineH;
            }

            if (a.Location.Length > 0 && y + lineH <= text.Bottom)
            {
                DrawText(g, a.Location, Font, new Rectangle(text.Left, y, text.Width, lineH), t.TextMuted, flags);
                y += lineH;
            }

            if (a.Description.Length > 0 && y + lineH <= text.Bottom)
            {
                DrawText(
                    g,
                    a.Description,
                    Font,
                    Rectangle.FromLTRB(text.Left, y + S(2), text.Right, text.Bottom),
                    t.TextMuted,
                    TextFormatFlags.Left
                        | TextFormatFlags.NoPadding
                        | TextFormatFlags.NoPrefix
                        | TextFormatFlags.WordBreak
                        | TextFormatFlags.EndEllipsis);
            }
        }

        if (sel)
        {
            Painter.DrawShape(g, t.Text, S(1.5f), Rectangle.Inflate(r, -S(1), -S(1)), rad, CornerShape);
        }
        else if (ghost)
        {
            Painter.DrawShape(g, color, S(1.5f), Rectangle.Inflate(r, -S(1), -S(1)), rad, CornerShape);
        }
    }

    #endregion

    /// <summary>
    /// TextRenderer ignores the Graphics clip unless asked; every scheduler label stays inside its area.
    /// </summary>
    private static void DrawText(
        Graphics g,
        string? text,
        Font font,
        Rectangle r,
        Color color,
        TextFormatFlags flags = TextFormatFlags.Default) =>
        TextRenderer.DrawText(g, text, font, r, color, flags | TextFormatFlags.PreserveGraphicsClipping);

    #region Mouse
    private DragKind _drag;

    private bool _dragStarted;
    private Point _downPoint;
    private ApptBox? _downBox;
    private DateTime _downTime;
    private object? _downResource;
    private bool _downAllDay;
    private (AppointmentOccurrence Source, DateTime Start, DateTime End, object? ResourceId, bool Copy)? _dragPreview;

    private Spot SpotAt(Point p) => _view switch
    {
        SchedulerView.Month => MonthSpot(p),
        SchedulerView.Timeline => TimelineSpot(p),
        SchedulerView.Agenda or SchedulerView.Year => default,
        _ => DaySpot(p),
    };

    /// <summary>
    /// Length of one selection step at a spot (a slot in the time grid, a day in the all-day area / month).
    /// </summary>
    private TimeSpan StepAt(Spot s) => s.AllDay
        ? TimeSpan.FromDays(1)
        : TimeSpan.FromMinutes(_view == SchedulerView.Timeline ? _tlSnap : _timeScale);

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        CommitInline();
        EnsureLayout();
        _tip?.Hide(this);
        var nav = NavHit(e.Location);
        if (nav.Item1 != NavPart.None)
        {
            _navDown = nav;
            Invalidate();
            return;
        }

        if (MoreLinkAt(e.Location) is DateTime moreDay)
        {
            View = SchedulerView.Day;
            SelectedDate = moreDay;
            return;
        }

        if (YearMouseDown(e))
        {
            return;
        }

        var box = BoxAt(e.Location);
        var spot = SpotAt(e.Location);
        _downPoint = e.Location;
        _dragStarted = false;
        _downBox = box;
        if (e.Button == MouseButtons.Right)
        {
            if (box != null)
            {
                SelectAppointment(box.Occ.Appointment, box.Occ);
            }
            else if (spot.Valid && !InSelection(spot))
            {
                SelectTimeRange(spot.Time, spot.Time + StepAt(spot), spot.Resource, spot.AllDay);
            }

            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            return;
        }

        if (box != null)
        {
            SelectAppointment(box.Occ.Appointment, box.Occ);
            if (e.Clicks >= 2)
            {
                OpenAppointment(box.Occ);
                return;
            }

            AppointmentClick?.Invoke(this, new AppointmentEventArgs(box.Occ.Appointment, box.Occ));
            if (_allowDrag && !box.Occ.Appointment.Locked && spot.Valid | _view == SchedulerView.Agenda)
            {
                var edge = EdgeAt(box, e.Location);
                _drag = edge < 0 ? DragKind.ResizeStart : edge > 0 ? DragKind.ResizeEnd : DragKind.Move;
                if (_view == SchedulerView.Agenda)
                {
                    _drag = DragKind.None;
                }

                _downTime = spot.Time;
                _downResource = spot.Resource;
                _downAllDay = spot.AllDay;
            }

            return;
        }

        if (!spot.Valid)
        {
            return;
        }

        if (e.Clicks >= 2 && _allowCreate)
        {
            if (!InSelection(spot))
            {
                SelectTimeRange(spot.Time, spot.Time + StepAt(spot), spot.Resource, spot.AllDay);
            }

            CreateFromSelection();
            return;
        }

        if (ModifierKeys.HasFlag(Keys.Shift) && _selStart is DateTime ss && Equals(_selResource, spot.Resource))
        {
            var start = spot.Time < ss ? spot.Time : ss;
            var end = spot.Time < ss ? (_selEnd ?? ss) : spot.Time + StepAt(spot);
            SelectTimeRange(start, end, spot.Resource, spot.AllDay);
            return;
        }

        SelectTimeRange(spot.Time, spot.Time + StepAt(spot), spot.Resource, spot.AllDay);
        _drag = DragKind.Select;
        _downTime = spot.Time;
        _downResource = spot.Resource;
        _downAllDay = spot.AllDay;
    }

    private bool InSelection(Spot s) => _selStart is DateTime a
        && _selEnd is DateTime b
        && s.Time >= a
        && s.Time < b
        && Equals(_selResource, s.Resource)
        && _selAllDay == s.AllDay;

    /// <summary>
    /// -1 near the start edge, +1 near the end edge, 0 inside (only where resizing is allowed).
    /// </summary>
    private int EdgeAt(ApptBox b, Point p)
    {
        // small boxes keep a grabbable middle: grips shrink to a quarter of the box
        int grip = Math.Min(S(6), (b.Vertical ? b.Bounds.Height : b.Bounds.Width) / 4);
        if (grip < 2)
        {
            return 0;
        }

        if (b.Vertical)
        {
            if (b.CanResizeStart && p.Y < b.Bounds.Top + grip)
            {
                return -1;
            }

            if (b.CanResizeEnd && p.Y >= b.Bounds.Bottom - grip)
            {
                return 1;
            }
        }
        else if (b.Style != BoxStyle.Line)
        {
            if (b.CanResizeStart && p.X < b.Bounds.Left + grip)
            {
                return -1;
            }

            if (b.CanResizeEnd && p.X >= b.Bounds.Right - grip)
            {
                return 1;
            }
        }

        return 0;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        EnsureLayout();
        var nav = NavHit(e.Location);
        if (nav != _navHot)
        {
            _navHot = nav;
            Invalidate();
        }

        if (_drag == DragKind.None && nav.Item1 == NavPart.None && YearMouseMove(e))
        {
            return;
        }

        if (_drag == DragKind.None)
        {
            var box = nav.Item1 == NavPart.None ? BoxAt(e.Location) : null;
            int edge = box != null && _allowDrag && !box.Occ.Appointment.Locked ? EdgeAt(box, e.Location) : 0;
            Cursor = edge != 0
                ? (box!.Vertical ? Cursors.SizeNS : Cursors.SizeWE)
                : nav.Item1 != NavPart.None || MoreLinkAt(e.Location) != null ? Cursors.Hand : Cursors.Default;
            UpdateTip(box, e.Location);
            return;
        }

        if (e.Button != MouseButtons.Left)
        {
            EndDrag(false);
            return;
        }

        if (!_dragStarted)
        {
            var sz = SystemInformation.DragSize;
            if (Math.Abs(e.X - _downPoint.X) < sz.Width && Math.Abs(e.Y - _downPoint.Y) < sz.Height)
            {
                return;
            }

            _dragStarted = true;
        }

        if (TryDragOut(e.Location))
        {
            return;
        }

        AutoScrollDrag(e.Location);
        var spot = SpotAt(e.Location);
        if (!spot.Valid)
        {
            return;
        }

        if (_drag == DragKind.Select)
        {
            if (spot.AllDay != _downAllDay)
            {
                return;
            }

            var res = _view == SchedulerView.Timeline ? _downResource : spot.Resource;
            if (!Equals(res, _downResource))
            {
                return;
            }

            var a = spot.Time < _downTime ? spot.Time : _downTime;
            var b = (spot.Time < _downTime ? _downTime : spot.Time) + StepAt(spot);
            if (_selStart != a || _selEnd != b)
            {
                SelectTimeRange(a, b, _downResource, _downAllDay);
            }

            return;
        }

        if (_downBox == null)
        {
            return;
        }

        var occ = _downBox.Occ;
        bool copy = ModifierKeys.HasFlag(Keys.Control) && _drag == DragKind.Move;
        DateTime ns = occ.Start;
        DateTime ne = occ.End;
        var step = TimeSpan.FromMinutes(_timeScale);
        object? resource = occ.Appointment.ResourceId;
        switch (_drag)
        {
            case DragKind.Move:
                {
                    TimeSpan delta;
                    if (_view == SchedulerView.Month || spot.AllDay != _downAllDay || occ.IsLong && _view is not SchedulerView.Timeline)
                    {
                        delta = TimeSpan.FromDays((spot.Time.Date - _downTime.Date).Days);
                    }
                    else
                    {
                        delta = spot.Time - _downTime;
                    }

                    ns = occ.Start + delta;
                    ne = occ.End + delta;
                    if (GroupsByResource && spot.Resource != null)
                    {
                        resource = spot.Resource;
                    }

                    break;
                }

            case DragKind.ResizeStart:
                ns = spot.AllDay || _view == SchedulerView.Month ? spot.Time.Date : spot.Time;
                var minLen = occ.IsLong ? TimeSpan.FromDays(1) : step;
                if (ns > ne - minLen)
                {
                    ns = ne - minLen;
                }

                break;
            case DragKind.ResizeEnd:
                ne = spot.AllDay || occ.IsLong && _view != SchedulerView.Timeline ? spot.Time.Date.AddDays(1) : spot.Time + step;
                var minL = occ.IsLong ? TimeSpan.FromDays(1) : step;
                if (ne < ns + minL)
                {
                    ne = ns + minL;
                }

                break;
        }

        var np = (occ, ns, ne, resource, copy);
        if (_dragPreview == null || _dragPreview.Value != np)
        {
            _dragPreview = np;
            Relayout();
        }
    }

    /// <summary>
    /// Whether the current view places appointments by resource (columns or timeline rows).
    /// </summary>
    private bool GroupsByResource => VisibleResources.Count > 0
        && (_view == SchedulerView.Timeline
            || _groupByResource && _view is SchedulerView.Day or SchedulerView.WorkWeek or SchedulerView.Week);

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (_navDown.Item1 != NavPart.None)
        {
            var hit = NavHit(e.Location);
            var down = _navDown;
            _navDown = default;
            Invalidate();
            if (hit == down)
            {
                NavClick(down.Item1, down.Item2);
            }

            return;
        }

        if (e.Button == MouseButtons.Right)
        {
            ShowContextMenu(e.Location);
            return;
        }

        EndDrag(true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _navHot = default;
        _tip?.Hide(this);
        _tipKey = null;
        Invalidate();
    }

    private void EndDrag(bool commit)
    {
        var kind = _drag;
        var preview = _dragPreview;
        _drag = DragKind.None;
        _dragPreview = null;
        _downBox = null;
        if (preview == null)
        {
            if (kind != DragKind.None)
            {
                Relayout();
            }

            return;
        }

        Relayout();
        if (!commit || !_dragStarted)
        {
            return;
        }

        var (src, ns, ne, res, copy) = preview.Value;
        if (ns == src.Start && ne == src.End && Equals(res, src.Appointment.ResourceId) && !copy)
        {
            return;
        }

        ApplyChange(
            src,
            kind == DragKind.Move ? (copy ? AppointmentChangeKind.Copy : AppointmentChangeKind.Move) : AppointmentChangeKind.Resize,
            ns,
            ne,
            res);
    }

    /// <summary>
    /// Moves / resizes / copies an occurrence as a drag would (raising AppointmentChanging / Changed). A series' occurrence is detached first.
    /// </summary>
    public bool ApplyChange(
        AppointmentOccurrence occurrence,
        AppointmentChangeKind kind,
        DateTime newStart,
        DateTime newEnd,
        object? newResourceId)
    {
        var a = occurrence.Appointment;
        var args = new AppointmentChangingEventArgs(a, occurrence, kind, newStart, newEnd, newResourceId);
        AppointmentChanging?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        XAppointment target;
        if (kind == AppointmentChangeKind.Copy)
        {
            target = a.Clone();
            target.Recurrence = null;
            target.Exceptions.Clear();
            Appointments.Add(target);
        }
        else
        {
            target = DetachOccurrence(occurrence);
        }

        // all-day items keep whole days
        var s = args.NewStart;
        var en = args.NewEnd;
        if (target.AllDay)
        {
            s = s.Date;
            en = en.Date <= s ? s.AddDays(1) : en.Date;
        }

        target.SetTimes(FromDisplayTime(target, s), FromDisplayTime(target, en));
        if (GroupsByResource || kind != AppointmentChangeKind.Resize)
        {
            target.ResourceId = args.NewResourceId;
        }

        SelectAppointment(target, null);
        AppointmentChanged?.Invoke(this, new AppointmentEventArgs(target, null));
        return true;
    }

    private void AutoScrollDrag(Point p)
    {
        if (!_vbar.Visible)
        {
            return;
        }

        var region = new Rectangle(_vbar.Left, _vbar.Top, _vbar.Width, _vbar.Height);
        if (p.Y < region.Top + S(16))
        {
            SetScroll(_scrollY - S(12));
        }
        else if (p.Y > region.Bottom - S(16))
        {
            SetScroll(_scrollY + S(12));
        }
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        if (ModifierKeys.HasFlag(Keys.Control) && _view is SchedulerView.Day or SchedulerView.WorkWeek or SchedulerView.Week)
        {
            SlotHeight += Math.Sign(e.Delta) * 2;
            return;
        }

        if (_view == SchedulerView.Month && !_vbar.Visible)
        {
            Navigate(-Math.Sign(e.Delta));
            return;
        }

        if (_vbar.Visible)
        {
            SetScroll(_scrollY - Math.Sign(e.Delta) * Math.Max(S(_slotHeight) * 2, S(40)) * SystemInformation.MouseWheelScrollLines / 3);
        }
    }

    private void UpdateTip(ApptBox? box, Point p)
    {
        object? key = box == null ? null : (box.Occ.Appointment, box.Occ.OriginalStart);
        if (Equals(key, _tipKey))
        {
            return;
        }

        _tipKey = key;
        if (box == null)
        {
            _tip?.Hide(this);
            return;
        }

        var o = box.Occ;
        var a = o.Appointment;
        var ci = CultureInfo.CurrentCulture;
        string when = a.AllDay
            ? (o.End - o.Start).TotalDays <= 1
                ? $"{o.Start:D} (all day)"
                : $"{o.Start.ToString("d", ci)} – {o.End.AddDays(-1).ToString("d", ci)} (all day)"
            : o.Start.Date == o.End.Date
                ? $"{o.Start.ToString("ddd d MMM", ci)}, {o.Start.ToString("t", ci)} – {o.End.ToString("t", ci)}"
                : $"{o.Start.ToString("g", ci)} – {o.End.ToString("g", ci)}";
        var lines = new List<string> { a.Subject.Length > 0 ? a.Subject : "(no subject)", when };
        if (a.Location.Length > 0)
        {
            lines.Add(a.Location);
        }

        if (ZoneTipLine(o) is { } zl)
        {
            lines.Add(zl);
        }

        if (a.Recurrence != null)
        {
            lines.Add(a.Recurrence.Describe(a.Start));
        }

        if (GroupsByResource && Resources.Find(a.ResourceId) is { } res)
        {
            lines.Add(res.Name);
        }

        lines.Add($"{GetLabelName(a.Label)} · {StatusText(a.Status)}");
        (_tip ??= new XToolTip()).ShowAt(string.Join("\n", lines), this, new Point(p.X + S(14), p.Y + S(18)), 6000);
    }

    internal static string StatusText(AppointmentStatus s) => s switch
    {
        AppointmentStatus.OutOfOffice => "Out of office",
        AppointmentStatus.WorkingElsewhere => "Working elsewhere",
        _ => s.ToString(),
    };

    #endregion

    #region Editing

    /// <summary>
    /// Double-click / Enter on an appointment: raises AppointmentDoubleClick, then opens the editor.
    /// </summary>
    public void OpenAppointment(AppointmentOccurrence occurrence)
    {
        var args = new AppointmentCancelEventArgs(occurrence.Appointment, occurrence);
        AppointmentDoubleClick?.Invoke(this, args);
        if (args.Cancel || !_allowEdit)
        {
            return;
        }

        ShowEditor(occurrence);
    }

    /// <summary>
    /// Opens the built-in editor for an occurrence (asking "this occurrence or the series?" for recurring ones).
    /// Returns true when the user saved or deleted.
    /// </summary>
    public bool ShowEditor(AppointmentOccurrence occurrence)
    {
        var a = occurrence.Appointment;
        var args = new AppointmentCancelEventArgs(a, occurrence);
        EditorShowing?.Invoke(this, args);
        if (args.Cancel)
        {
            return false;
        }

        bool series = true;
        if (occurrence.IsRecurring)
        {
            var choice = AppointmentEditorForm.AskSeries(FindForm(), a.Subject, "Open");
            if (choice == null)
            {
                return false;
            }

            series = choice.Value;
        }

        var working = a.Clone();
        if (!series)
        {
            working.Recurrence = null;
            working.Exceptions.Clear();
            var ws = FromDisplayTime(a, occurrence.Start);
            working.SetTimes(ws, ws + a.Duration);
        }

        using var f = new AppointmentEditorForm(this, working, isNew: false, canDelete: !a.Locked);
        var result = f.ShowDialog(FindForm());
        if (result == DialogResult.Abort)
        {
            return DeleteAppointment(a, series ? null : occurrence);
        }

        if (result != DialogResult.OK)
        {
            return false;
        }

        if (series)
        {
            a.CopyFrom(working);
        }
        else
        {
            var detached = DetachOccurrence(occurrence);
            detached.CopyFrom(working);
        }

        AppointmentChanged?.Invoke(this, new AppointmentEventArgs(a, occurrence));
        return true;
    }

    /// <summary>
    /// Opens the editor for a new appointment over the selected time (or the next hour); returns it when saved.
    /// </summary>
    public XAppointment? CreateFromSelection(string subject = "", bool showEditor = true)
    {
        if (!_allowCreate)
        {
            return null;
        }

        var (s, e, res, allDay) = SelectionOrDefault();
        var a = new XAppointment(subject, s, e)
        {
            AllDay = allDay,
            ResourceId = res
        };
        if (showEditor)
        {
            var args = new AppointmentCancelEventArgs(a, null);
            EditorShowing?.Invoke(this, args);
            if (args.Cancel)
            {
                return null;
            }

            using var f = new AppointmentEditorForm(this, a, isNew: true, canDelete: false);
            if (f.ShowDialog(FindForm()) != DialogResult.OK)
            {
                return null;
            }
        }

        return AddAppointment(a) ? a : null;
    }

    private (DateTime Start, DateTime End, object? Resource, bool AllDay) SelectionOrDefault()
    {
        if (_selStart is DateTime s && _selEnd is DateTime e)
        {
            bool allDay = _selAllDay
                || _view == SchedulerView.Month
                || (e - s).TotalDays >= 1
                    && s.TimeOfDay == TimeSpan.Zero
                    && e.TimeOfDay == TimeSpan.Zero
                    && _view != SchedulerView.Timeline;
            return (s, e, _selResource, allDay);
        }

        var now = CurrentTime;
        var start = _date + (now.Date == _date ? new TimeSpan(now.Hour + 1, 0, 0) : _workStart);
        if (start.Date != _date)
        {
            start = _date + _workStart;
        }

        return (start, start.AddHours(1), null, false);
    }

    private void ShowContextMenu(Point p)
    {
        var menu = new XContextMenuStrip();
        var occ = SelectedOccurrence;
        var box = BoxAt(p);
        if (box != null)
        {
            occ = box.Occ;
        }

        if (box != null && occ != null)
        {
            var a = occ.Appointment;
            menu.Items.Add(new ToolStripMenuItem("Open", null, (_, _) => OpenAppointment(occ))
            {
                Enabled = _allowEdit,
                ShortcutKeyDisplayString = "Enter"
            });
            var label = new ToolStripMenuItem("Label") { Enabled = !a.Locked };
            for (int i = 0; i < ChartPalette.SlotCount; i++)
            {
                int slot = i;
                var swatch = new Bitmap(S(12), S(12));
                using (var g = Graphics.FromImage(swatch))
                {
                    g.Clear(Color.Transparent);
                    using var b = new SolidBrush(GetLabelColor(slot));
                    g.FillEllipse(b, 0, 0, swatch.Width - 1, swatch.Height - 1);
                }

                label.DropDownItems.Add(new ToolStripMenuItem(
                    GetLabelName(slot),
                    swatch,
                    (_, _) => a.Label = slot)
                { Checked = a.Label == slot });
            }

            menu.Items.Add(label);
            var status = new ToolStripMenuItem("Show as") { Enabled = !a.Locked };
            foreach (var st in Enum.GetValues<AppointmentStatus>())
            {
                status.DropDownItems.Add(new ToolStripMenuItem(StatusText(st), null, (_, _) => a.Status = st) { Checked = a.Status == st });
            }

            menu.Items.Add(status);
            menu.Items.Add(new ToolStripSeparator());
            if (occ.IsRecurring)
            {
                menu.Items.Add(new ToolStripMenuItem(
                    "Delete this occurrence",
                    null,
                    (_, _) => DeleteAppointment(a, occ))
                { Enabled = _allowEdit && !a.Locked });
                menu.Items.Add(new ToolStripMenuItem(
                    "Delete series",
                    null,
                    (_, _) => DeleteAppointment(a))
                { Enabled = _allowEdit && !a.Locked });
            }
            else
            {
                menu.Items.Add(new ToolStripMenuItem("Delete", null, (_, _) => DeleteAppointment(a))
                {
                    Enabled = _allowEdit && !a.Locked,
                    ShortcutKeyDisplayString = "Del"
                });
            }
        }
        else
        {
            menu.Items.Add(new ToolStripMenuItem("New appointment", null, (_, _) => CreateFromSelection()) { Enabled = _allowCreate });
            menu.Items.Add(new ToolStripMenuItem("New all-day event", null, (_, _) =>
            {
                var (s, e, res, _) = SelectionOrDefault();
                SelectTimeRange(s.Date, e.TimeOfDay == TimeSpan.Zero && e > s ? e.Date : e.Date.AddDays(1), res, allDay: true);
                CreateFromSelection();
            })
            {
                Enabled = _allowCreate
            });
            menu.Items.Add(new ToolStripMenuItem("New recurring appointment", null, (_, _) =>
            {
                var (s, e, res, allDay) = SelectionOrDefault();
                var a = new XAppointment("", s, e)
                {
                    AllDay = allDay,
                    ResourceId = res,
                    Recurrence = RecurrenceRule.Weekly(RecurrenceRule.ToFlag(s.DayOfWeek))
                };
                using var f = new AppointmentEditorForm(this, a, isNew: true, canDelete: false);
                if (f.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    AddAppointment(a);
                }
            })
            {
                Enabled = _allowCreate
            });
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem("Go to today", null, (_, _) => GoToToday()) { ShortcutKeyDisplayString = "Home" });
            var views = new ToolStripMenuItem("View");
            for (int i = 0; i < s_viewNames.Length; i++)
            {
                var (v, text) = s_viewNames[i];
                views.DropDownItems.Add(new ToolStripMenuItem(text, null, (_, _) => View = v)
                {
                    Checked = _view == v,
                    ShortcutKeyDisplayString = $"Ctrl+{i + 1}"
                });
            }

            menu.Items.Add(views);
            if (_view is SchedulerView.Day or SchedulerView.WorkWeek or SchedulerView.Week)
            {
                var scale = new ToolStripMenuItem("Time scale");
                foreach (var m in new[] { 5, 10, 15, 30, 60 })
                {
                    scale.DropDownItems.Add(new ToolStripMenuItem(
                        $"{m} minutes",
                        null,
                        (_, _) => TimeScale = m)
                    { Checked = _timeScale == m });
                }

                menu.Items.Add(scale);
            }
        }

        menu.Closed += (_, _) => BeginInvoke(menu.Dispose);
        menu.Show(this, p);
    }

    #endregion

    #region Inline create (type over a selection)

    private TextBox? _inline;

    private (DateTime Start, DateTime End, object? Resource, bool AllDay) _inlineRange;

    /// <summary>
    /// Typing over a selected time range starts a new appointment with that text as its subject.
    /// </summary>
    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        base.OnKeyPress(e);
        if (e.Handled || !_allowCreate || char.IsControl(e.KeyChar) || _selStart == null || _view == SchedulerView.Agenda)
        {
            return;
        }

        BeginInline(e.KeyChar.ToString());
        e.Handled = true;
    }

    private void BeginInline(string text)
    {
        CancelInline();
        _inlineRange = SelectionOrDefault();
        var r = SelectionBounds();
        if (r.IsEmpty)
        {
            return;
        }

        _inline = new TextBox
        {
            BorderStyle = BorderStyle.FixedSingle,
            Text = text,
            Font = Font,
            BackColor = Theme.InputBack,
            ForeColor = Theme.Text
        };
        _inline.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                CommitInline();
                Focus();
            }
            else if (e.KeyCode == Keys.Escape)
            {
                e.SuppressKeyPress = true;
                CancelInline();
                Focus();
            }
        };
        _inline.LostFocus += (_, _) => BeginInvoke(CommitInline);
        Controls.Add(_inline);
        _inline.SetBounds(r.Left + S(2), r.Top + S(2), Math.Max(S(80), r.Width - S(4)), _inline.PreferredHeight);
        _inline.Focus();
        _inline.SelectionStart = _inline.Text.Length;
    }

    private void CommitInline()
    {
        if (_inline == null)
        {
            return;
        }

        var text = _inline.Text.Trim();
        var (s, e, res, allDay) = _inlineRange;
        CancelInline();
        if (text.Length == 0)
        {
            return;
        }

        AddAppointment(new XAppointment(text, s, e)
        {
            AllDay = allDay,
            ResourceId = res
        });
    }

    private void CancelInline()
    {
        var ed = _inline;
        _inline = null;
        if (ed != null)
        {
            Controls.Remove(ed);
            ed.Dispose();
        }
    }

    /// <summary>
    /// Client bounds of the selected range (the first cell it covers), for the inline editor.
    /// </summary>
    private Rectangle SelectionBounds() => _view switch
    {
        SchedulerView.Month => MonthSelectionBounds(),
        SchedulerView.Timeline => TimelineSelectionBounds(),
        SchedulerView.Agenda or SchedulerView.Year => Rectangle.Empty,
        _ => DaySelectionBounds(),
    };

    #endregion

    #region Keyboard

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up
            or Keys.Down
            or Keys.Left
            or Keys.Right
            or Keys.Home
            or Keys.PageUp
            or Keys.PageDown
            or Keys.Enter
            or Keys.Delete
            or Keys.Escape
            or Keys.Tab
        || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Control && e.KeyCode is >= Keys.D1 and <= Keys.D7)
        {
            View = s_viewNames[e.KeyCode - Keys.D1].View;
            e.Handled = true;
            return;
        }

        switch (e.KeyCode)
        {
            case Keys.Escape when _drag != DragKind.None:
                EndDrag(false);
                break;
            case Keys.Escape:
                ClearSelection();
                break;
            case Keys.PageUp:
                Navigate(-1);
                break;
            case Keys.PageDown:
                Navigate(1);
                break;
            case Keys.Home:
                GoToToday();
                break;
            case Keys.Delete when _selAppt != null && _allowEdit:
                DeleteAppointment(_selAppt, SelectedOccurrence);
                break;
            case Keys.Enter when SelectedOccurrence is { } so:
                OpenAppointment(so);
                break;
            case Keys.Enter when _selStart != null && _allowCreate:
                CreateFromSelection();
                break;
            case Keys.Tab:
                CycleAppointment(e.Shift ? -1 : 1);
                break;
            case Keys.Left or Keys.Right or Keys.Up or Keys.Down:
                MoveSelection(e.KeyCode, e.Shift);
                break;
            case Keys.F2 when _selStart != null && _allowCreate:
                BeginInline("");
                break;
            default:
                return;
        }

        e.Handled = true;
    }

    /// <summary>
    /// Tab / Shift+Tab: the next or previous appointment in the visible range.
    /// </summary>
    private void CycleAppointment(int dir)
    {
        var occ = GetOccurrences(VisibleStart, VisibleEnd);
        if (occ.Count == 0)
        {
            return;
        }

        int i = occ.FindIndex(IsSelected);
        i = i < 0 ? (dir > 0 ? 0 : occ.Count - 1) : (i + dir + occ.Count) % occ.Count;
        SelectAppointment(occ[i].Appointment, occ[i]);
        if (_view is SchedulerView.Day or SchedulerView.WorkWeek or SchedulerView.Week && !occ[i].IsLong)
        {
            ScrollToTime(occ[i].Start.TimeOfDay);
        }
    }

    /// <summary>
    /// Arrow keys move (Shift extends) the selected time range.
    /// </summary>
    private void MoveSelection(Keys key, bool extend)
    {
        bool grid = _view is SchedulerView.Day or SchedulerView.WorkWeek or SchedulerView.Week;
        var slot = TimeSpan.FromMinutes(_timeScale);
        DateTime s = _selStart ?? (grid ? _date + _workStart : _date);
        DateTime e = _selEnd ?? s + (grid ? slot : TimeSpan.FromDays(1));
        bool allDay = _selAllDay || !grid && _view != SchedulerView.Timeline;
        TimeSpan delta = key switch
        {
            Keys.Left => TimeSpan.FromDays(-1),
            Keys.Right => TimeSpan.FromDays(1),
            Keys.Up => _view == SchedulerView.Month ? TimeSpan.FromDays(-7) : grid && !allDay ? -slot : TimeSpan.FromDays(-1),
            _ => _view == SchedulerView.Month ? TimeSpan.FromDays(7) : grid && !allDay ? slot : TimeSpan.FromDays(1),
        };
        if (extend)
        {
            e += delta;
            if (e <= s)
            {
                e = s + (allDay || !grid ? TimeSpan.FromDays(1) : slot);
            }
        }
        else
        {
            var len = allDay || !grid ? TimeSpan.FromDays(1) : slot;
            s = (key is Keys.Down or Keys.Right ? e - len : s) + delta;
            e = s + len;
        }

        SelectTimeRange(s, e, _selResource, allDay);
        if (s < VisibleStart || s >= VisibleEnd)
        {
            SelectedDate = s.Date;
        }

        if (grid && !allDay)
        {
            ScrollToTime(s.TimeOfDay);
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
            DateNavigator = null;
        }

        base.Dispose(disposing);
    }
}
