using System.ComponentModel;
using XUI.Grid;
using XUI.Navigation;

namespace XUI.Scheduling;

public partial class XScheduler
{
    /// <summary>
    /// Data format carrying iCalendar text (dragging appointments out puts them on the data object in this format).
    /// </summary>
    public const string CalendarFormat = "text/calendar";

    private bool _allowDragOut;
    private int _dropMinutes = 60;
    private string _dragSubjectMember = "";
    private string _dragDurationMember = "";
    private List<XAppointment>? _dropTemplates;
    private string? _dropIcs;
    private SchedulerDragData? _dropPayload;
    private bool _draggingOut;

    /// <summary>
    /// Raised when data is dragged in, after the built-in conversion; fill in Appointments for your own data.
    /// </summary>
    public event EventHandler<SchedulerDragConvertEventArgs>? ConvertDragData;

    /// <summary>
    /// Raised before dropped data becomes appointments; edit them or cancel.
    /// </summary>
    public event EventHandler<SchedulerDropEventArgs>? AppointmentsDropping;

    /// <summary>
    /// Raised after dropped appointments were added (e.g. remove the item from an "unscheduled" list).
    /// </summary>
    public event EventHandler<SchedulerDroppedEventArgs>? AppointmentsDropped;

    /// <summary>
    /// Accept drops from other controls: list view items, grid rows, tree nodes, other schedulers' appointments, text,
    /// iCalendar data and .ics files. Items become appointments at the drop point.
    /// </summary>
    [Category("Behavior"), DefaultValue(false), Description("Accept list items, grid rows, tree nodes, text, .ics files and other schedulers' appointments dropped on the calendar.")]
    public override bool AllowDrop
    {
        get => base.AllowDrop;
        set => base.AllowDrop = value;
    }

    [Category("Behavior"), DefaultValue(false), Description("Dragging an appointment past the edge carries it to another scheduler (Move takes it out of this one, Ctrl copies) or to other apps as text / iCalendar.")]
    public bool AllowDragOut
    {
        get => _allowDragOut;
        set => _allowDragOut = value;
    }

    [Category("Behavior"), DefaultValue(60), Description("Length (minutes) of an appointment made from dropped data that has no duration of its own.")]
    public int DefaultDropDuration
    {
        get => _dropMinutes;
        set => _dropMinutes = Math.Clamp(value, 5, 24 * 60);
    }

    [Category("Behavior"), DefaultValue(""), Description("Property of dropped objects (grid rows, item Tags) used as the subject. Empty = Subject, Title, Name, Text or Caption.")]
    public string DragSubjectMember
    {
        get => _dragSubjectMember;
        set => _dragSubjectMember = value ?? "";
    }

    [Category("Behavior"), DefaultValue(""), Description("Property of dropped objects giving the duration (TimeSpan, or a number of minutes). Empty = Duration, DurationMinutes, Minutes, Hours or Estimate.")]
    public string DragDurationMember
    {
        get => _dragDurationMember;
        set => _dragDurationMember = value ?? "";
    }

    #region Converting dropped data

    /// <summary>
    /// The appointment templates the built-in conversion makes from a data object (empty when nothing fits).
    /// </summary>
    public List<XAppointment> ConvertDataObject(IDataObject data)
    {
        var list = new List<XAppointment>();
        if (data.GetData(typeof(SchedulerDragData)) is SchedulerDragData sd)
        {
            var c = sd.Appointment.Clone();
            c.Id = sd.Appointment.Id;
            list.Add(c);
            return list;
        }

        if (data.GetData(typeof(XAppointment)) is XAppointment ap)
        {
            list.Add(ap.Clone());
            return list;
        }

        if (data.GetData(typeof(GridRowDragData)) is GridRowDragData rows)
        {
            foreach (var item in rows.Items)
            {
                if (item != null)
                {
                    list.Add(FromObject(item, null));
                }
            }

            return list;
        }

        if (data.GetData(XListView.DragFormat) is ListItemDragData li)
        {
            foreach (var item in li.Items)
            {
                var a = item.Tag != null ? FromObject(item.Tag, item.Text) : Template(item.Text, null);
                if (a.Description.Length == 0 && item.Description.Length > 0)
                {
                    a.Description = item.Description;
                }

                list.Add(a);
            }

            return list;
        }

        if (data.GetData(typeof(XTreeNode).FullName!) is XTreeNode node)
        {
            list.Add(node.Tag != null ? FromObject(node.Tag, node.Text) : Template(node.Text, null));
            return list;
        }

        if (data.GetDataPresent(CalendarFormat) && data.GetData(CalendarFormat) is string cal)
        {
            list.AddRange(ICalendar.Import(cal));
            if (list.Count > 0)
            {
                return list;
            }
        }

        string? text = data.GetDataPresent(DataFormats.UnicodeText) ? data.GetData(DataFormats.UnicodeText) as string
            : data.GetDataPresent(DataFormats.Text) ? data.GetData(DataFormats.Text) as string : null;
        if (text != null)
        {
            if (text.TrimStart().StartsWith("BEGIN:VCALENDAR", StringComparison.OrdinalIgnoreCase))
            {
                list.AddRange(ICalendar.Import(text));
                return list;
            }

            foreach (var line in text.Split('\n').Select(l => l.Trim().Split('\t')[0].Trim()).Where(l => l.Length > 0).Take(20))
            {
                list.Add(Template(line, null));
            }
        }

        return list;
    }

    private XAppointment Template(string subject, TimeSpan? duration) =>
        new(subject, DateTime.Today, DateTime.Today + (duration is { } d && d > TimeSpan.Zero ? d : TimeSpan.FromMinutes(_dropMinutes)));

    /// <summary>
    /// An appointment template from any object: an XAppointment, or properties named like Subject / Duration / Location.
    /// </summary>
    private XAppointment FromObject(object item, string? fallbackSubject)
    {
        if (item is XAppointment ap)
        {
            return ap.Clone();
        }

        if (item is SchedulerDragData sd)
        {
            return sd.Appointment.Clone();
        }

        var props = TypeDescriptor.GetProperties(item);
        object? Get(params string[] names)
        {
            foreach (var n in names)
            {
                if (n.Length > 0 && props.Find(n, true) is { } p)
                {
                    try
                    {
                        var v = p.GetValue(item);
                        if (v != null && v != DBNull.Value)
                        {
                            return v;
                        }
                    }
                    catch
                    {
                    }
                }
            }

            return null;
        }

        string subject = Get(
            _dragSubjectMember,
            "Subject",
            "Title",
            "Name",
            "Text",
            "Caption")?.ToString() ?? fallbackSubject ?? item.ToString() ?? "";
        TimeSpan? dur = null;
        object? dv = null;
        string durName = "";
        foreach (var n in new[] { _dragDurationMember, "Duration", "DurationMinutes", "Minutes", "Hours", "DurationHours", "Estimate" })
        {
            if (n.Length == 0 || Get(n) is not { } v)
            {
                continue;
            }

            dv = v;
            durName = n;
            break;
        }

        bool hours = durName.Contains("Hour", StringComparison.OrdinalIgnoreCase)
            || durName.Equals("Estimate", StringComparison.OrdinalIgnoreCase);
        switch (dv)
        {
            case TimeSpan ts:
                dur = ts;
                break;
            case IConvertible c when dv is not string and not bool and not DateTime:
                try
                {
                    double n = c.ToDouble(null);
                    if (n > 0)
                    {
                        dur = hours ? TimeSpan.FromHours(n) : TimeSpan.FromMinutes(n);
                    }
                }
                catch
                {
                }

                break;
        }

        var a = Template(subject, dur);
        if (Get("Location") is { } loc)
        {
            a.Location = loc.ToString() ?? "";
        }

        if (Get("Description", "Notes") is { } desc && !ReferenceEquals(desc, subject))
        {
            a.Description = desc.ToString() ?? "";
        }

        if (Get("Label", "ColorSlot") is IConvertible lab)
        {
            try
            {
                a.Label = lab.ToInt32(null);
            }
            catch
            {
            }
        }

        if (Get("ResourceId") is { } res)
        {
            a.ResourceId = res;
        }

        if (Get("AllDay") is bool ad && ad)
        {
            a.AllDay = true;
            a.SetTimes(a.Start.Date, a.Start.Date.AddDays(Math.Max(1, Math.Ceiling((dur ?? TimeSpan.FromDays(1)).TotalDays))));
        }

        if (Get("TimeZoneId") is string tz)
        {
            a.TimeZoneId = tz;
        }

        a.Tag = item;
        return a;
    }

    #endregion

    #region Drop target

    protected override void OnDragEnter(DragEventArgs e)
    {
        base.OnDragEnter(e);
        _dropTemplates = null;
        _dropIcs = null;
        if (e.Data == null || !AllowDrop)
        {
            return;
        }

        _dropPayload = e.Data.GetData(typeof(SchedulerDragData)) as SchedulerDragData;
        if (e.Data.GetDataPresent(DataFormats.FileDrop) && e.Data.GetData(DataFormats.FileDrop) is string[] files)
        {
            var ics = files.Where(f => f.EndsWith(".ics", StringComparison.OrdinalIgnoreCase) && File.Exists(f)).ToList();
            if (ics.Count > 0)
            {
                _dropIcs = string.Join("\r\n", ics.Select(File.ReadAllText));
                return;
            }
        }

        var templates = _dropPayload?.Source == this ? [] : ConvertDataObject(e.Data);
        var args = new SchedulerDragConvertEventArgs(e.Data, templates);
        if (_dropPayload?.Source != this)
        {
            ConvertDragData?.Invoke(this, args);
        }

        _dropTemplates = args.Appointments;
    }

    protected override void OnDragOver(DragEventArgs e)
    {
        base.OnDragOver(e);
        e.Effect = DragDropEffects.None;
        if (e.Data == null || !AllowDrop)
        {
            return;
        }

        if (_dropIcs != null)
        {
            e.Effect = e.AllowedEffect.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : DragDropEffects.None;
            return;
        }

        var p = PointToClient(new Point(e.X, e.Y));
        AutoScrollDrag(p);
        // our own appointment dragged out and back: behave like a normal move
        if (_dropPayload is { Source: var src, SourceOccurrence: { } so } && src == this)
        {
            if (!TryPlace(p, [so.Appointment], out var placedSelf))
            {
                ClearDropPreview();
                return;
            }

            bool copySelf = (e.KeyState & 8) != 0;
            var (s0, e0, r0, _) = placedSelf[0];
            SetDropPreview(so, s0, s0 + (so.End - so.Start), GroupsByResource ? r0 : so.Appointment.ResourceId, copySelf);
            e.Effect = copySelf ? DragDropEffects.Copy : DragDropEffects.Move;
            return;
        }

        if (_dropTemplates is not { Count: > 0 } || !TryPlace(p, _dropTemplates, out var placed))
        {
            ClearDropPreview();
            return;
        }

        var first = _dropTemplates[0];
        var (s, en, res, _) = placed[0];
        SetDropPreview(new AppointmentOccurrence(first, s, en, false, first.Start), s, en, res, true);
        bool ctrl = (e.KeyState & 8) != 0;
        e.Effect = _dropPayload?.Source != null && !ctrl && e.AllowedEffect.HasFlag(DragDropEffects.Move) ? DragDropEffects.Move
            : e.AllowedEffect.HasFlag(DragDropEffects.Copy) ? DragDropEffects.Copy : e.AllowedEffect & DragDropEffects.Move;
    }

    protected override void OnDragLeave(EventArgs e)
    {
        base.OnDragLeave(e);
        ClearDropPreview();
    }

    protected override void OnDragDrop(DragEventArgs e)
    {
        base.OnDragDrop(e);
        var templates = _dropTemplates;
        var ics = _dropIcs;
        var payload = _dropPayload;
        _dropTemplates = null;
        _dropIcs = null;
        _dropPayload = null;
        ClearDropPreview();
        if (e.Data == null || !AllowDrop)
        {
            return;
        }

        if (ics != null)
        {
            ImportICalendar(ics);
            return;
        }

        var p = PointToClient(new Point(e.X, e.Y));
        if (payload is { SourceOccurrence: { } so } && payload.Source == this)
        {
            if (!TryPlace(p, [so.Appointment], out var self))
            {
                return;
            }

            var (s0, _, r0, _) = self[0];
            bool copy = e.Effect == DragDropEffects.Copy;
            ApplyChange(
                so,
                copy ? AppointmentChangeKind.Copy : AppointmentChangeKind.Move,
                s0,
                s0 + (so.End - so.Start),
                GroupsByResource ? r0 : so.Appointment.ResourceId);
            return;
        }

        if (templates is not { Count: > 0 } || !TryPlace(p, templates, out var placed))
        {
            return;
        }

        var made = new List<XAppointment>();
        for (int i = 0; i < templates.Count; i++)
        {
            var tmpl = templates[i];
            var a = tmpl.Clone();
            if (payload?.Source != null && e.Effect == DragDropEffects.Move && Appointments.Find(tmpl.Id) == null)
            {
                a.Id = tmpl.Id;
            }

            var (s, en, res, allDay) = placed[i];
            a.AllDay = allDay;
            a.SetTimes(FromDisplayTime(a, s), FromDisplayTime(a, en));
            if (GroupsByResource)
            {
                a.ResourceId = res;
            }

            made.Add(a);
        }

        var args = new SchedulerDropEventArgs(e.Data, made, placed[0].Start, placed[0].Resource, placed[0].AllDay, e.Effect);
        AppointmentsDropping?.Invoke(this, args);
        if (args.Cancel)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        var added = made.Where(AddAppointment).ToList();
        if (added.Count == 0)
        {
            e.Effect = DragDropEffects.None;
            return;
        }

        if (payload != null)
        {
            payload.Accepted = true;
        }

        Focus();
        AppointmentsDropped?.Invoke(this, new SchedulerDroppedEventArgs(added, e.Data));
    }

    /// <summary>
    /// Where templates land when dropped at a point: back to back from the slot under it (all-day items and drops on the
    /// all-day area / month cells take whole days). False when the point isn't over the calendar.
    /// </summary>
    private bool TryPlace(
        Point p,
        IReadOnlyList<XAppointment> templates,
        out List<(DateTime Start, DateTime End, object? Resource, bool AllDay)> placed)
    {
        placed = [];
        EnsureLayout();
        if (_view is SchedulerView.Agenda or SchedulerView.Year)
        {
            return false;
        }

        var spot = SpotAt(p);
        if (!spot.Valid)
        {
            return false;
        }

        bool dayCells = spot.AllDay || _view == SchedulerView.Month;
        var cursor = spot.Time;
        if (_view == SchedulerView.Month)
        {
            cursor = spot.Time.Date + _workStart;
        }

        var dayCursor = spot.Time.Date;
        foreach (var t in templates)
        {
            bool allDay = t.AllDay || spot.AllDay;
            if (allDay)
            {
                int days = t.AllDay ? Math.Max(1, (int)Math.Ceiling((t.End.Date - t.Start.Date).TotalDays)) : 1;
                placed.Add((dayCursor, dayCursor.AddDays(days), spot.Resource, true));
                if (!dayCells)
                {
                    dayCursor = dayCursor.AddDays(days);
                }
            }
            else
            {
                var len = t.End - t.Start;
                if (len <= TimeSpan.Zero)
                {
                    len = TimeSpan.FromMinutes(_dropMinutes);
                }

                placed.Add((cursor, cursor + len, spot.Resource, false));
                cursor += len;
            }
        }

        return placed.Count > 0;
    }

    private void SetDropPreview(AppointmentOccurrence occ, DateTime s, DateTime e, object? res, bool copy)
    {
        var np = (occ, s, e, res, copy);
        if (_dragPreview == null || _dragPreview.Value != np)
        {
            _dragPreview = np;
            Relayout();
        }
    }

    private void ClearDropPreview()
    {
        if (_dragPreview == null || _drag != DragKind.None)
        {
            return;
        }

        _dragPreview = null;
        Relayout();
    }

    #endregion

    #region Drag source

    /// <summary>
    /// Starts an OLE drag of an occurrence (as AllowDragOut does when a move leaves the control). Returns the effect.
    /// </summary>
    public DragDropEffects DoDragOut(AppointmentOccurrence occurrence)
    {
        var a = occurrence.Appointment;
        var tmpl = a.Clone();
        tmpl.Id = a.Id;
        tmpl.Recurrence = null;
        tmpl.Exceptions.Clear();
        var s = FromDisplayTime(a, occurrence.Start);
        tmpl.SetTimes(s, s + (occurrence.End - occurrence.Start));
        var data = new SchedulerDragData(tmpl)
        {
            Source = this,
            SourceOccurrence = occurrence
        };
        _draggingOut = true;
        DragDropEffects result;
        try
        {
            result = DoDragDrop(data.ToDataObject(), a.Locked ? DragDropEffects.Copy : DragDropEffects.Copy | DragDropEffects.Move);
        }
        finally
        {
            _draggingOut = false;
        }

        if (result == DragDropEffects.Move && data.Accepted && !a.Locked)
        {
            DeleteAppointment(a, occurrence.IsRecurring ? occurrence : null);
        }

        return result;
    }

    /// <summary>
    /// Called while a Move drag is in progress: past the edge, hand over to OLE drag and drop.
    /// </summary>
    private bool TryDragOut(Point p)
    {
        if (!_allowDragOut || _draggingOut || _drag != DragKind.Move || _downBox == null || ClientRectangle.Contains(p))
        {
            return false;
        }

        var occ = _downBox.Occ;
        _drag = DragKind.None;
        _dragPreview = null;
        _downBox = null;
        Relayout();
        Update();
        DoDragOut(occ);
        return true;
    }

    #endregion
}
