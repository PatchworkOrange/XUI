using System.ComponentModel;

namespace XUI.Scheduling;

public partial class XScheduler
{
    #region Reminders

    private bool _reminders = true;

    private bool _reminderWindow = true;
    private readonly HashSet<(XAppointment, DateTime)> _dismissed = [];
    private readonly Dictionary<(XAppointment, DateTime), DateTime> _snoozed = [];
    private readonly Dictionary<(XAppointment, DateTime), SchedulerReminder> _active = [];
    private SchedulerReminderWindow? _window;
    private CancellationTokenSource? _wait;
    private DateTime _lastIdleCheck;

    /// <summary>
    /// Raised when reminders come due. Set Handled to show your own UI instead of the reminder window.
    /// </summary>
    public event EventHandler<SchedulerReminderEventArgs>? ReminderDue;

    [Category("Behavior"), DefaultValue(true), Description("Fire reminders for appointments with ReminderMinutes.")]
    public bool EnableReminders
    {
        get => _reminders;
        set
        {
            _reminders = value;
            ScheduleReminderCheck();
        }
    }

    [Category("Behavior"), DefaultValue(true), Description("Show the built-in reminder window when reminders come due (else only ReminderDue is raised).")]
    public bool ShowReminderWindow
    {
        get => _reminderWindow;
        set => _reminderWindow = value;
    }

    /// <summary>
    /// The clock reminders use (tests and demos can supply their own).
    /// </summary>
    [Browsable(false), DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<DateTime> Clock { get; set; } = () => DateTime.Now;

    /// <summary>
    /// Reminders currently due and not dismissed or snoozed (what the reminder window lists).
    /// </summary>
    [Browsable(false)]
    public IReadOnlyList<SchedulerReminder> ActiveReminders => [.. _active.Values.OrderBy(r => r.Occurrence.Start)];

    /// <summary>
    /// Finds reminders due at <paramref name="now"/> (the clock by default) that haven't been dismissed or snoozed.
    /// </summary>
    public IReadOnlyList<SchedulerReminder> GetDueReminders(DateTime? now = null)
    {
        var at = now ?? CurrentTime;
        int lead = Appointments.Select(a => a.ReminderMinutes ?? -1).DefaultIfEmpty(-1).Max();
        if (lead < 0)
        {
            return [];
        }

        var list = new List<SchedulerReminder>();
        foreach (var o in GetOccurrences(at.AddDays(-1), at.AddMinutes(lead + 1)))
        {
            if (o.Appointment.ReminderMinutes is not int m)
            {
                continue;
            }

            var key = (o.Appointment, o.OriginalStart);
            if (_dismissed.Contains(key))
            {
                continue;
            }

            var due = _snoozed.TryGetValue(key, out var until) ? until : o.Start.AddMinutes(-m);
            if (due <= at && o.End > at.AddDays(-1))
            {
                list.Add(new SchedulerReminder(o, due));
            }
        }

        return list;
    }

    /// <summary>
    /// Checks for reminders now: newly due ones raise <see cref="ReminderDue"/> and appear in the reminder window.
    /// </summary>
    public void CheckReminders(DateTime? now = null)
    {
        if (!_reminders || IsDisposed)
        {
            return;
        }

        var due = GetDueReminders(now);
        var fresh = due.Where(r => !_active.ContainsKey(r.Key)).ToList();
        foreach (var r in due)
        {
            _active[r.Key] = r;
        }

        if (fresh.Count > 0)
        {
            var args = new SchedulerReminderEventArgs(fresh);
            ReminderDue?.Invoke(this, args);
            if (!args.Handled && _reminderWindow && !DesignMode)
            {
                ShowReminders();
            }
            else
            {
                _window?.Refill();
            }
        }

        ScheduleReminderCheck(now);
    }

    /// <summary>
    /// Stops a reminder for good (this occurrence only).
    /// </summary>
    public void DismissReminder(SchedulerReminder r)
    {
        _dismissed.Add(r.Key);
        _snoozed.Remove(r.Key);
        _active.Remove(r.Key);
        _window?.Refill();
    }

    /// <summary>
    /// Reminds again after <paramref name="delay"/>.
    /// </summary>
    public void SnoozeReminder(SchedulerReminder r, TimeSpan delay)
    {
        _snoozed[r.Key] = CurrentTime + delay;
        _active.Remove(r.Key);
        _window?.Refill();
        ScheduleReminderCheck();
    }

    /// <summary>
    /// Opens the reminder window (it also opens by itself when reminders come due).
    /// </summary>
    public void ShowReminders()
    {
        if (_window == null || _window.IsDisposed)
        {
            _window = new SchedulerReminderWindow(this);
            var owner = FindForm();
            if (owner != null && owner.Visible)
            {
                // centred over the app (CenterParent only works for dialogs)
                _window.StartPosition = FormStartPosition.Manual;
                var ob = owner.WindowState == FormWindowState.Minimized ? Screen.FromControl(owner).WorkingArea : owner.Bounds;
                _window.Location = new Point(ob.Left + (ob.Width - _window.Width) / 2, ob.Top + (ob.Height - _window.Height) / 3);
                _window.Show(owner);
            }
            else
            {
                _window.Show();
            }
        }
        else
        {
            _window.Refill();
            if (!_window.Visible)
            {
                _window.Show();
            }
        }
    }

    /// <summary>
    /// The next moment a reminder falls due, or null.
    /// </summary>
    public DateTime? NextReminderTime(DateTime? now = null)
    {
        var at = now ?? CurrentTime;
        DateTime? next = null;
        foreach (var due in _snoozed.Values)
        {
            if (due > at && (next == null || due < next))
            {
                next = due;
            }
        }

        foreach (var o in GetOccurrences(at, at.AddDays(8)))
        {
            if (o.Appointment.ReminderMinutes is not int m
                || _dismissed.Contains((o.Appointment, o.OriginalStart))
                || _snoozed.ContainsKey((o.Appointment, o.OriginalStart)))
            {
                continue;
            }

            var due = o.Start.AddMinutes(-m);
            if (due > at && (next == null || due < next))
            {
                next = due;
            }
        }

        return next;
    }

    /// <summary>
    /// One wait until the next due reminder (no polling); re-planned whenever appointments change.
    /// </summary>
    private void ScheduleReminderCheck(DateTime? now = null)
    {
        _wait?.Cancel();
        _wait = null;
        if (!_reminders || DesignMode || !IsHandleCreated || now != null)
        {
            return;
        }

        if (NextReminderTime() is not DateTime next)
        {
            return;
        }

        var delay = next - CurrentTime;
        if (delay > TimeSpan.FromDays(1))
        {
            delay = TimeSpan.FromDays(1); // re-plan daily (sleep / clock changes)
        }

        var cts = _wait = new CancellationTokenSource();
        Task.Delay(delay < TimeSpan.Zero ? TimeSpan.Zero : delay, cts.Token).ContinueWith(t =>
        {
            if (t.IsCanceled || IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                BeginInvoke(() => CheckReminders());
            }
            catch (InvalidOperationException)
            {
            }
        }, TaskScheduler.Default);
    }

    private void OnIdleReminders(object? sender, EventArgs e)
    {
        // a cheap safety net (computer woke from sleep, clock changed): at most once a minute
        var now = DateTime.UtcNow;
        if ((now - _lastIdleCheck).TotalSeconds < 60)
        {
            return;
        }

        _lastIdleCheck = now;
        CheckReminders();
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        AttachReminders();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        DetachReminders();
        base.OnHandleDestroyed(e);
    }

    private void AttachReminders()
    {
        if (DesignMode)
        {
            return;
        }

        Application.Idle += OnIdleReminders;
        ScheduleReminderCheck();
    }

    private void DetachReminders()
    {
        Application.Idle -= OnIdleReminders;
        _wait?.Cancel();
        _window?.Close();
    }

    #endregion
}
