using XUI.Charts;
using XUI.Controls;
using XUI.Forms;

namespace XUI.Scheduling;

/// <summary>
/// The scheduler's built-in appointment editor: subject, location, start / end (date + time), all day, label, show-as,
/// resource, reminder, recurrence (frequency, interval, weekdays, monthly by day or by "nth weekday", end) and notes.
/// Save returns OK, Delete returns Abort; the appointment passed in is edited in place only on Save.
/// </summary>
public sealed partial class AppointmentEditorForm : XForm
{
    private readonly XScheduler _owner = null!;
    private readonly XAppointment _appt = null!;
    private readonly XCheckBox[] _days;
    private bool _showZone;
    private static readonly int[] s_reminders = [-1, 0, 5, 10, 15, 30, 60, 120, 1440];

    public AppointmentEditorForm()
    {
        InitializeComponent();
        _days = [_day0, _day1, _day2, _day3, _day4, _day5, _day6];
    }

    public AppointmentEditorForm(XScheduler owner, XAppointment appointment, bool isNew, bool canDelete)
        : this()
    {
        _owner = owner;
        _appt = appointment;
        Text = isNew ? "New appointment" : appointment.Subject.Length > 0 ? appointment.Subject : "Appointment";
        Font = owner.Font;
        _delete.Visible = canDelete;
        _error.ForeColor = ChartPalette.Critical;
        ApplyOptionalRows();
        FillLists();
        LoadValues();
    }

    private int L(int v) => LogicalToDeviceUnits(v);

    /// <summary>
    /// The designer shows every row. A time zone row only appears when zones are in play (the scheduler has one set,
    /// extra rulers, or the item has its own), and the resource picker only when the scheduler has resources.
    /// </summary>
    private void ApplyOptionalRows()
    {
        _showZone = _owner.TimeZoneId.Length > 0 || _owner.AdditionalTimeZones.Length > 0 || _appt.TimeZoneId.Length > 0;
        if (!_showZone)
        {
            int rowTop = _zone.Top;
            int shift = _label.Top - _zone.Top;
            _zone.Visible = false;
            _zoneLabel.Visible = false;
            foreach (Control c in _content.Controls)
            {
                if (c.Top > rowTop)
                {
                    c.Top -= shift;
                }
            }
        }

        if (_owner.Resources.Count == 0)
        {
            _resource.Visible = false;
            _reminderLabel.Visible = false;
            _resourceLabel.Text = "Reminder";
            _reminder.Bounds = _resource.Bounds;
        }
    }

    private void FillLists()
    {
        var dayNames = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat;
        for (int i = 0; i < 7; i++)
        {
            var dow = (DayOfWeek)(((int)_owner.WeekStartDay + i) % 7);
            _days[i].Text = dayNames.GetShortestDayName(dow);
            _days[i].Tag = dow;
        }

        for (int i = 0; i < ChartPalette.SlotCount; i++)
        {
            _label.Items.Add(_owner.GetLabelName(i));
        }

        foreach (var s in Enum.GetValues<AppointmentStatus>())
        {
            _status.Items.Add(XScheduler.StatusText(s));
        }

        _zone.Items.Add($"Calendar time ({SchedulerTimeZones.ShortName(_owner.DisplayTimeZone)}, follows the scheduler)");
        foreach (var z in SchedulerTimeZones.All)
        {
            _zone.Items.Add(z.DisplayName);
        }

        _resource.Items.Add("(none)");
        foreach (var r in _owner.Resources)
        {
            _resource.Items.Add(r.Name);
        }

        foreach (var m in s_reminders)
        {
            _reminder.Items.Add(m < 0
                ? "None"
                : m == 0
                    ? "At start"
                    : m < 60 ? $"{m} minutes before" : m < 1440 ? $"{m / 60} hour{(m >= 120 ? "s" : "")} before" : "1 day before");
        }

        _repeat.Items.AddRange(["Never", "Daily", "Every weekday", "Weekly", "Monthly", "Yearly"]);
        _endMode.Items.AddRange(["Never", "After", "On date"]);
    }

    private void SaveButton_Click(object? sender, EventArgs e)
    {
        if (TrySave())
        {
            DialogResult = DialogResult.OK;
            Close();
        }
    }

    private void DeleteButton_Click(object? sender, EventArgs e)
    {
        DialogResult = DialogResult.Abort;
        Close();
    }

    private void AllDay_CheckedChanged(object? sender, EventArgs e)
    {
        _startTime.Visible = !_allDay.Checked;
        _endTime.Visible = !_allDay.Checked;
        _zone.Enabled = !_allDay.Checked;
    }

    private void Repeat_SelectedIndexChanged(object? sender, EventArgs e)
    {
        LayoutDynamic();
        UpdateSummary();
    }

    private void EndMode_SelectedIndexChanged(object? sender, EventArgs e)
    {
        _count.Visible = _endMode.SelectedIndex == 1;
        _until.Visible = _endMode.SelectedIndex == 2;
        UpdateSummary();
    }

    private void Recurrence_Changed(object? sender, EventArgs e)
    {
        if (_owner != null)
        {
            UpdateSummary();
        }
    }

    private void StartDate_ValueChanged(object? sender, EventArgs e)
    {
        if (_owner == null)
        {
            return;
        }

        FillMonthlyModes();
        UpdateSummary();
    }

    private void AppointmentEditorForm_Shown(object? sender, EventArgs e)
    {
        _subject.Focus();
    }

    /// <summary>
    /// Positions the recurrence block, notes and buttons for the current Repeat choice.
    /// </summary>
    private void LayoutDynamic()
    {
        int idx = _repeat.SelectedIndex;
        bool recur = idx > 0;
        _recurPanel.Visible = recur;
        bool weekly = idx == 3;
        bool monthly = idx is 4 or 5;
        foreach (var d in _days)
        {
            d.Visible = weekly;
        }

        _monthlyMode.Visible = monthly;
        _interval.Visible = _intervalUnit.Visible = _everyLabel.Visible = idx != 2;
        _intervalUnit.Text = idx switch
        {
            1 => "day(s)",
            3 => "week(s)",
            4 => "month(s)",
            5 => "year(s)",
            _ => ""
        };
        // stack only the rows that apply: every-N / monthly mode, weekdays, ends, summary
        int rowH = L(32);
        int gap = L(8);
        int y0 = 0;
        if (_interval.Visible || monthly)
        {
            _everyLabel.Top = _intervalUnit.Top = y0 + L(7);
            _interval.Top = _monthlyMode.Top = y0;
            y0 += rowH + gap;
        }

        if (weekly)
        {
            foreach (var d in _days)
            {
                d.Top = y0 + L(6);
            }

            y0 += rowH + gap;
        }

        _endLabel.Top = y0 + L(7);
        _endMode.Top = _count.Top = _until.Top = y0;
        y0 += rowH + L(4);
        _summary.Top = y0;
        int recurH = recur ? _summary.Bottom + L(6) : 0;
        _recurPanel.Height = recurH;
        int y = _recurPanel.Top + recurH;
        _notes.Top = y;
        y = _notes.Bottom + L(4);
        _error.Top = y;
        y = _error.Bottom + L(6);
        _save.Top = y;
        _cancel.Top = y;
        _delete.Top = y;
        SetDialogContentSize(new Size(_content.Width, y + _save.Height + L(16)));
    }

    private void DrawLabelItem(object? s, DrawItemEventArgs e)
    {
        e.DrawBackground();
        if (e.Index < 0)
        {
            return;
        }

        int d = L(12);
        var b = e.Bounds;
        using (var br = new SolidBrush(_owner.GetLabelColor(e.Index)))
        {
            e.Graphics.FillEllipse(br, b.Left + L(6), b.Top + (b.Height - d) / 2, d, d);
        }

        TextRenderer.DrawText(
            e.Graphics,
            _label.Items[e.Index]?.ToString(),
            e.Font ?? Font,
            Rectangle.FromLTRB(b.Left + L(24), b.Top, b.Right, b.Bottom),
            e.ForeColor,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }

    private void FillMonthlyModes()
    {
        var start = _startDate.Value ?? _appt.Start;
        int keep = Math.Max(0, _monthlyMode.SelectedIndex);
        int nth = (start.Day - 1) / 7 + 1;
        bool last = start.AddDays(7).Month != start.Month;
        string[] ord = ["first", "second", "third", "fourth", "fifth"];
        var dayName = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat.GetDayName(start.DayOfWeek);
        _monthlyMode.Items.Clear();
        _monthlyMode.Items.Add($"on day {start.Day}");
        _monthlyMode.Items.Add($"on the {ord[Math.Min(4, nth - 1)]} {dayName}");
        if (last)
        {
            _monthlyMode.Items.Add($"on the last {dayName}");
        }

        _monthlyMode.SelectedIndex = Math.Min(keep, _monthlyMode.Items.Count - 1);
    }

    private void LoadValues()
    {
        var a = _appt;
        _subject.Text = a.Subject;
        _location.Text = a.Location;
        _notes.Text = a.Description;
        _allDay.Checked = a.AllDay;
        var zi = a.TimeZoneId.Length == 0 || SchedulerTimeZones.Find(a.TimeZoneId) is not { } az
            ? -1
            : SchedulerTimeZones.All.ToList().FindIndex(z => z.Id == az.Id);
        _zone.SelectedIndex = zi + 1;
        _zone.Enabled = !a.AllDay;
        _startDate.Value = a.Start.Date;
        _startTime.Value = a.Start.TimeOfDay;
        var end = a.AllDay ? (a.End.Date > a.Start.Date ? a.End.Date.AddDays(-1) : a.Start.Date) : a.End;
        _endDate.Value = end.Date;
        _endTime.Value = end.TimeOfDay;
        _startTime.Visible = _endTime.Visible = !a.AllDay;
        _label.SelectedIndex = Math.Clamp(a.Label, 0, ChartPalette.SlotCount - 1);
        _status.SelectedIndex = (int)a.Status;
        int ri = _owner.Resources.ToList().FindIndex(r => Equals(r.Id, a.ResourceId));
        _resource.SelectedIndex = ri + 1;
        _reminder.SelectedIndex = Math.Max(0, Array.IndexOf(s_reminders, a.ReminderMinutes ?? -1));
        FillMonthlyModes();
        var r = a.Recurrence;
        _endMode.SelectedIndex = r?.Count != null ? 1 : r?.Until != null ? 2 : 0;
        _count.Value = r?.Count ?? 10;
        _until.Value = r?.Until ?? a.Start.Date.AddMonths(3);
        _count.Visible = _endMode.SelectedIndex == 1;
        _until.Visible = _endMode.SelectedIndex == 2;
        var days = r?.Days ?? WeekDays.None;
        if (r?.Frequency == RecurrenceFrequency.Weekly && days == WeekDays.None)
        {
            days = RecurrenceRule.ToFlag(a.Start.DayOfWeek);
        }

        if (r == null)
        {
            days = RecurrenceRule.ToFlag(a.Start.DayOfWeek);
        }

        foreach (var d in _days)
        {
            d.Checked = RecurrenceRule.Has(days, (DayOfWeek)d.Tag!);
        }

        _interval.Value = r?.Interval ?? 1;
        _repeat.SelectedIndex = r == null ? 0 : r.Frequency switch
        {
            RecurrenceFrequency.Daily => r.Days == WeekDays.WorkDays ? 2 : 1,
            RecurrenceFrequency.Weekly => 3,
            RecurrenceFrequency.Monthly => 4,
            _ => 5,
        };
        if (r is { WeekOfMonth: not 0 })
        {
            _monthlyMode.SelectedIndex = r.WeekOfMonth < 0 && _monthlyMode.Items.Count > 2 ? 2 : 1;
        }

        LayoutDynamic();
        UpdateSummary();
    }

    /// <summary>
    /// The rule the form describes (null for "Never").
    /// </summary>
    private RecurrenceRule? BuildRule(DateTime start)
    {
        int idx = _repeat.SelectedIndex;
        if (idx <= 0)
        {
            return null;
        }

        var r = new RecurrenceRule
        {
            Interval = (int)_interval.Value,
            WeekStart = _owner.WeekStartDay
        };
        switch (idx)
        {
            case 1:
                r.Frequency = RecurrenceFrequency.Daily;
                break;
            case 2:
                r.Frequency = RecurrenceFrequency.Daily;
                r.Days = WeekDays.WorkDays;
                r.Interval = 1;
                break;
            case 3:
                r.Frequency = RecurrenceFrequency.Weekly;
                foreach (var d in _days)
                {
                    if (d.Checked)
                    {
                        r.Days |= RecurrenceRule.ToFlag((DayOfWeek)d.Tag!);
                    }
                }

                if (r.Days == WeekDays.None)
                {
                    r.Days = RecurrenceRule.ToFlag(start.DayOfWeek);
                }

                break;
            default:
                r.Frequency = idx == 4 ? RecurrenceFrequency.Monthly : RecurrenceFrequency.Yearly;
                if (_monthlyMode.SelectedIndex >= 1)
                {
                    r.Days = RecurrenceRule.ToFlag(start.DayOfWeek);
                    r.WeekOfMonth = _monthlyMode.SelectedIndex == 2 ? -1 : (start.Day - 1) / 7 + 1;
                }

                break;
        }

        if (_endMode.SelectedIndex == 1)
        {
            r.Count = (int)_count.Value;
        }
        else if (_endMode.SelectedIndex == 2 && _until.Value is DateTime u)
        {
            r.Until = u.Date;
        }

        return r;
    }

    private void UpdateSummary()
    {
        var start = (_startDate.Value ?? _appt.Start).Date + _startTime.Value;
        _summary.Text = BuildRule(start)?.Describe(start) ?? "";
    }

    private bool TrySave()
    {
        var sd = (_startDate.Value ?? _appt.Start).Date;
        var ed = (_endDate.Value ?? sd).Date;
        DateTime start;
        DateTime end;
        if (_allDay.Checked)
        {
            start = sd;
            end = ed.AddDays(1);
        }
        else
        {
            start = sd + _startTime.Value;
            end = ed + _endTime.Value;
        }

        if (end < start)
        {
            _error.Text = "The end is before the start.";
            return false;
        }

        var rule = BuildRule(start);
        if (rule != null
            && end - start > TimeSpan.FromDays(rule.Frequency == RecurrenceFrequency.Daily ? rule.Interval : 7 * rule.Interval)
            && rule.Frequency is RecurrenceFrequency.Daily or RecurrenceFrequency.Weekly)
        {
            _error.Text = "The appointment is longer than how often it repeats.";
            return false;
        }

        var a = _appt;
        a.Subject = _subject.Text.Trim();
        a.Location = _location.Text.Trim();
        a.Description = _notes.Text;
        a.AllDay = _allDay.Checked;
        if (_showZone)
        {
            a.TimeZoneId = _zone.SelectedIndex > 0 ? SchedulerTimeZones.All[_zone.SelectedIndex - 1].Id : "";
        }

        a.SetTimes(start, end);
        a.Label = _label.SelectedIndex;
        a.Status = (AppointmentStatus)Math.Max(0, _status.SelectedIndex);
        if (_owner.Resources.Count > 0)
        {
            a.ResourceId = _resource.SelectedIndex > 0 ? _owner.Resources[_resource.SelectedIndex - 1].Id : null;
        }

        int rm = s_reminders[Math.Max(0, _reminder.SelectedIndex)];
        a.ReminderMinutes = rm < 0 ? null : rm;
        bool ruleChanged = a.Recurrence?.ToString() != rule?.ToString();
        a.Recurrence = rule;
        if (ruleChanged)
        {
            a.Exceptions.Clear();
        }

        return true;
    }

    /// <summary>
    /// "Open this occurrence or the series?" — true = series, false = occurrence, null = cancelled.
    /// </summary>
    public static bool? AskSeries(IWin32Window? owner, string subject, string verb)
    {
        using var f = new RecurringItemChoiceForm(subject, verb);
        return f.ShowDialog(owner) == DialogResult.OK ? f.Series : null;
    }
}
