using System.Globalization;
using System.Xml.Linq;

namespace XUI.Scheduling;

/// <summary>
/// Reads and writes Microsoft Project XML (MSPDI, "Project.xml"): tasks with outline levels, start / duration /
/// % complete / milestone / manual / start-no-earlier-than / notes / baseline 0, links (FS, SS, FF, SF with lag),
/// resources with max units, assignments, and the standard calendar's working days and holidays.
/// Durations are whole working days of 8 hours.
/// </summary>
public static partial class GanttProjectXml
{
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/project";

    private const int MinutesPerDay = 480;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    private static string Date(DateTime d, int hour) => d.Date.AddHours(hour).ToString("yyyy-MM-dd'T'HH:mm:ss", Inv);
    private static string Hours(int days) => $"PT{days * MinutesPerDay / 60}H0M0S";

    private static int LinkCode(GanttLinkType t) => t switch
    {
        GanttLinkType.FinishToFinish => 0,
        GanttLinkType.StartToFinish => 2,
        GanttLinkType.StartToStart => 3,
        _ => 1
    };

    private static GanttLinkType LinkType(int code) => code switch
    {
        0 => GanttLinkType.FinishToFinish,
        2 => GanttLinkType.StartToFinish,
        3 => GanttLinkType.StartToStart,
        _ => GanttLinkType.FinishToStart
    };

    public static string Export(XGantt gantt, string projectName = "Project")
    {
        var all = gantt.AllTasks;
        var uid = new Dictionary<GanttTask, int>();
        for (int i = 0; i < all.Count; i++)
        {
            uid[all[i]] = i + 1;
        }

        var resUid = gantt.Resources.Select((r, i) => (r, i + 1)).ToDictionary(x => x.r, x => x.Item2);
        var cal = gantt.Calendar;

        var weekDays = WeekDaysOf(cal);
        // named calendars: the chart's list plus any calendar a task uses directly
        var named = gantt.Calendars.Concat(all.Select(t => t.Calendar).OfType<GanttCalendar>()).Distinct().ToList();
        var calUid = named.Select((c, i) => (c, i + 2)).ToDictionary(x => x.c, x => x.Item2);

        var tasks = new XElement(Ns + "Tasks");
        foreach (var t in all)
        {
            var x = new XElement(Ns + "Task",
                new XElement(Ns + "UID", uid[t]), new XElement(Ns + "ID", t.Id), new XElement(Ns + "Name", t.Name),
                new XElement(Ns + "OutlineNumber", t.Wbs), new XElement(Ns + "OutlineLevel", t.Level + 1),
                new XElement(Ns + "Start", Date(t.Start, 8)),
                new XElement(Ns + "Finish", Date(t.IsMilestone ? t.Start : t.Finish, t.IsMilestone ? 8 : 17)),
                new XElement(Ns + "Duration", Hours(t.Duration)), new XElement(Ns + "DurationFormat", 7),
                new XElement(Ns + "Work", HoursD(t.Work)), new XElement(Ns + "EffortDriven", t.EffortDriven ? 1 : 0),
                new XElement(Ns + "Milestone", t.IsMilestone ? 1 : 0), new XElement(Ns + "Summary", t.IsSummary ? 1 : 0),
                new XElement(Ns + "PercentComplete", t.Progress), new XElement(Ns + "Manual", t.Manual ? 1 : 0),
                new XElement(Ns + "ConstraintType", t.StartConstraint != null ? 4 : 0));
            if (t.Calendar is { } tc && calUid.TryGetValue(tc, out var cu))
            {
                x.Add(new XElement(Ns + "CalendarUID", cu));
            }

            if (t.StartConstraint is DateTime c)
            {
                x.Add(new XElement(Ns + "ConstraintDate", Date(c, 8)));
            }

            if (t.Notes.Length > 0)
            {
                x.Add(new XElement(Ns + "Notes", t.Notes));
            }

            foreach (var d in gantt.Dependencies.Where(d => d.Successor == t))
            {
                x.Add(new XElement(Ns + "PredecessorLink", new XElement(
                    Ns + "PredecessorUID",
                    uid[d.Predecessor]), new XElement(Ns + "Type", LinkCode(d.Type)),
                    new XElement(Ns + "LinkLag", d.Lag * MinutesPerDay * 10), new XElement(Ns + "LagFormat", 7)));
            }

            if (t.IsSplit)
            {
                x.Add(new XElement(
                    Ns + "ExtendedAttribute",
                    new XElement(Ns + "FieldID", SplitsFieldId),
                    new XElement(Ns + "Value", t.SplitsText)));
            }

            for (int n = 0; n < GanttTask.BaselineCount; n++)
            {
                if (t.GetBaselineStart(n) is not DateTime bs)
                {
                    continue;
                }

                var be = t.GetBaselineEnd(n) ?? bs;
                int bd = gantt.Calendar.WorkDaysBetween(bs, be);
                x.Add(new XElement(Ns + "Baseline", new XElement(Ns + "Number", n), new XElement(Ns + "Start", Date(bs, 8)),
                    new XElement(
                        Ns + "Finish",
                        Date(be > bs ? be.AddDays(-1) : bs, be > bs ? 17 : 8)), new XElement(Ns + "Duration", Hours(bd))));
            }

            tasks.Add(x);
        }

        var resources = new XElement(Ns + "Resources");
        foreach (var (r, id) in resUid)
        {
            resources.Add(new XElement(Ns + "Resource", new XElement(Ns + "UID", id), new XElement(Ns + "ID", id), new XElement(
                Ns + "Name",
                r.Name),
                new XElement(Ns + "Type", 1), new XElement(Ns + "MaxUnits", (r.MaxUnits / 100.0).ToString("0.00", Inv))));
        }

        var assignments = new XElement(Ns + "Assignments");
        int aid = 1;
        foreach (var t in all.Where(t => !t.IsSummary))
        {
            foreach (var r in t.Resources.Where(resUid.ContainsKey))
            {
                assignments.Add(new XElement(Ns + "Assignment", new XElement(Ns + "UID", aid++), new XElement(Ns + "TaskUID", uid[t]),
                    new XElement(Ns + "ResourceUID", resUid[r]), new XElement(
                        Ns + "Units",
                        (t.GetUnits(r) / 100.0).ToString("0.##", Inv))));
            }
        }

        var start = all.Count > 0 ? gantt.ProjectStart : DateTime.Today;
        var doc = new XDocument(new XDeclaration("1.0", "UTF-8", "yes"),
            new XElement(Ns + "Project",
                new XElement(Ns + "SaveVersion", 14), new XElement(
                    Ns + "Name",
                    projectName + ".xml"), new XElement(Ns + "Title", projectName),
                new XElement(Ns + "ScheduleFromStart", 1), new XElement(Ns + "StartDate", Date(start, 8)),
                new XElement(Ns + "MinutesPerDay", MinutesPerDay), new XElement(Ns + "MinutesPerWeek", MinutesPerDay * 5),
                new XElement(Ns + "CalendarUID", 1),
                new XElement(
                    Ns + "ExtendedAttributes",
                    new XElement(
                        Ns + "ExtendedAttribute",
                        new XElement(Ns + "FieldID", SplitsFieldId),
                        new XElement(Ns + "FieldName", "Text1"),
                        new XElement(Ns + "Alias", "XUI splits"))),
                new XElement(Ns + "Calendars", new[] { new XElement(
                    Ns + "Calendar",
                    new XElement(Ns + "UID", 1),
                    new XElement(Ns + "Name", "Standard"),
                    new XElement(Ns + "IsBaseCalendar", 1),
                    weekDays) }
                    .Concat(named.Select(nc => new XElement(Ns + "Calendar", new XElement(Ns + "UID", calUid[nc]), new XElement(
                        Ns + "Name",
                        nc.Name.Length > 0 ? nc.Name : "Calendar " + calUid[nc]),
                        new XElement(Ns + "IsBaseCalendar", 1), WeekDaysOf(nc))))),
                tasks, resources, assignments));
        using var sw = new Utf8StringWriter();
        doc.Save(sw);
        return sw.ToString();
    }

    /// <summary>
    /// Text1: where split pauses are kept ("3/2, 7/1" = after 3 days pause 2, after 7 days pause 1).
    /// </summary>
    private const int SplitsFieldId = 188743731;

    private static string HoursD(double days) => System.Xml.XmlConvert.ToString(TimeSpan.FromMinutes(Math.Round(days * MinutesPerDay)));

    private static XElement WeekDaysOf(GanttCalendar cal)
    {
        var weekDays = new XElement(Ns + "WeekDays");
        for (int d = 1; d <= 7; d++)
        {
            bool work = RecurrenceRule.Has(cal.WorkDays, (DayOfWeek)(d - 1));
            var wd = new XElement(Ns + "WeekDay", new XElement(Ns + "DayType", d), new XElement(Ns + "DayWorking", work ? 1 : 0));
            if (work)
            {
                wd.Add(new XElement(Ns + "WorkingTimes",
                    new XElement(Ns + "WorkingTime", new XElement(Ns + "FromTime", "08:00:00"), new XElement(Ns + "ToTime", "12:00:00")),
                    new XElement(Ns + "WorkingTime", new XElement(Ns + "FromTime", "13:00:00"), new XElement(Ns + "ToTime", "17:00:00"))));
            }

            weekDays.Add(wd);
        }

        foreach (var h in cal.Holidays.OrderBy(x => x))
        {
            weekDays.Add(new XElement(Ns + "WeekDay", new XElement(Ns + "DayType", 0), new XElement(Ns + "DayWorking", 0),
                new XElement(
                    Ns + "TimePeriod",
                    new XElement(Ns + "FromDate", Date(h, 0)),
                    new XElement(Ns + "ToDate", Date(h, 23).Replace("23:00:00", "23:59:00")))));
        }

        return weekDays;
    }

    /// <summary>
    /// Replaces the chart's tasks, links, resources and calendar with a Project XML document.
    /// </summary>
    public static void Import(XGantt gantt, string xml)
    {
        XDocument doc;
        try
        {
            doc = XDocument.Parse(xml);
        }
        catch (System.Xml.XmlException ex)
        {
            throw new FormatException("That isn't an XML file: " + ex.Message, ex);
        }

        var root = doc.Root;
        if (root == null || root.Name.LocalName != "Project")
        {
            throw new FormatException("That isn't a Microsoft Project XML file (no <Project> root).");
        }

        XNamespace ns = root.Name.Namespace;
        string? V(XElement e, string name) => e.Element(ns + name)?.Value;
        int I(XElement e, string name, int def = 0) => int.TryParse(V(e, name), NumberStyles.Integer, Inv, out int v) ? v : def;
        DateTime? D(XElement e, string name) => DateTime.TryParse(V(e, name), Inv, DateTimeStyles.None, out var d) ? d : null;
        int minutesPerDay = I(root, "MinutesPerDay", MinutesPerDay);
        if (minutesPerDay <= 0)
        {
            minutesPerDay = MinutesPerDay;
        }

        int Days(string? duration)
        {
            if (string.IsNullOrEmpty(duration))
            {
                return 0;
            }

            try
            {
                return (int)Math.Round(System.Xml.XmlConvert.ToTimeSpan(duration).TotalMinutes / minutesPerDay);
            }
            catch (FormatException)
            {
                return 0;
            }
        }

        var built = new List<(GanttTask Task, int Uid, XElement X)>();
        var stack = new List<GanttTask>();
        var roots = new List<GanttTask>();
        foreach (var x in root.Element(ns + "Tasks")?.Elements(ns + "Task") ?? [])
        {
            int level = I(x, "OutlineLevel", 1);
            if (level <= 0 || x.Element(ns + "IsNull")?.Value == "1")
            {
                continue; // the project summary task / blank rows
            }

            var start = D(x, "Start") ?? DateTime.Today;
            bool milestone = I(x, "Milestone") == 1;
            var t = new GanttTask(V(x, "Name") ?? "", start.Date, milestone ? 0 : Days(V(x, "Duration")));
            t.SetProgressSilently(I(x, "PercentComplete"));
            t.SetNameSilently(t.Name, V(x, "Notes") ?? "");
            bool manual = I(x, "Manual") == 1;
            DateTime? bStart = null;
            DateTime? bEnd = null;
            var bl = x.Elements(ns + "Baseline").FirstOrDefault(b => I(b, "Number") == 0);
            if (bl != null && D(bl, "Start") is DateTime bs)
            {
                bStart = bs.Date;
                bEnd = D(bl, "Finish") is DateTime bf
                    ? (bf.Date > bs.Date || Days(V(bl, "Duration")) > 0 ? bf.Date.AddDays(1) : bs.Date)
                    : bs.Date;
            }

            t.SetMiscSilently(-1, manual, true, bStart, bEnd);
            foreach (var b in x.Elements(ns + "Baseline"))
            {
                int n = I(b, "Number");
                if (n is < 1 or >= GanttTask.BaselineCount || D(b, "Start") is not DateTime ns0)
                {
                    continue;
                }

                var bf = D(b, "Finish");
                t.SetExtraBaselineSilently(
                    n,
                    ns0.Date,
                    bf is DateTime f1 ? (f1.Date > ns0.Date || Days(V(b, "Duration")) > 0 ? f1.Date.AddDays(1) : ns0.Date) : ns0.Date);
            }

            t.SetEffortDrivenSilently(I(x, "EffortDriven") == 1);
            foreach (var ea in x.Elements(ns + "ExtendedAttribute"))
            {
                if (I(ea, "FieldID") == SplitsFieldId)
                {
                    t.SetSplitsSilently(GanttTask.ParseSplits(V(ea, "Value")));
                }
            }

            if (I(x, "ConstraintType") is 2 or 4 && D(x, "ConstraintDate") is DateTime cd)
            {
                t.SetConstraintSilently(cd.Date);
            }

            while (stack.Count >= level)
            {
                stack.RemoveAt(stack.Count - 1);
            }

            if (stack.Count == 0)
            {
                roots.Add(t);
            }
            else
            {
                stack[^1].Children.Add(t);
            }

            stack.Add(t);
            built.Add((t, I(x, "UID", built.Count + 1), x));
        }

        var byUid = built.GroupBy(b => b.Uid).ToDictionary(g => g.Key, g => g.First().Task);

        var resources = new Dictionary<int, GanttResource>();
        foreach (var x in root.Element(ns + "Resources")?.Elements(ns + "Resource") ?? [])
        {
            var name = V(x, "Name");
            if (string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var r = new GanttResource(name);
            if (double.TryParse(V(x, "MaxUnits"), NumberStyles.Float, Inv, out double mu) && mu > 0)
            {
                r.MaxUnits = (int)Math.Round(mu * 100);
            }

            resources[I(x, "UID", resources.Count + 1)] = r;
        }

        gantt.BeginUndoGroup("Import project");
        gantt.BeginUpdate();
        try
        {
            gantt.Tasks.Clear();
            gantt.Resources.Clear();
            foreach (var r in resources.Values)
            {
                gantt.Resources.Add(r);
            }

            gantt.Tasks.AddRange(roots);
            foreach (var x in root.Element(ns + "Assignments")?.Elements(ns + "Assignment") ?? [])
            {
                if (byUid.TryGetValue(I(x, "TaskUID", -1), out var t)
                    && resources.TryGetValue(I(x, "ResourceUID", -1), out var r)
                    && !t.Resources.Contains(r))
                {
                    t.Resources.Add(r);
                    if (double.TryParse(V(x, "Units"), NumberStyles.Float, Inv, out double units) && units > 0)
                    {
                        t.SetUnitsSilently(r, (int)Math.Round(units * 100));
                    }
                }
            }

            foreach (var (t, _, x) in built)
            {
                foreach (var l in x.Elements(ns + "PredecessorLink"))
                {
                    if (byUid.TryGetValue(I(l, "PredecessorUID", -1), out var p) && p != t && !p.IsSummary && !t.IsSummary)
                    {
                        gantt.Link(p, t, LinkType(I(l, "Type", 1)), (int)Math.Round(I(l, "LinkLag") / 10.0 / minutesPerDay));
                    }
                }
            }

            // calendars: the project's base calendar (or the first one) is the chart's; the others become named calendars
            var cals = root.Element(ns + "Calendars")?.Elements(ns + "Calendar").ToList() ?? [];
            int calUid = I(root, "CalendarUID", 1);
            var calX = cals.FirstOrDefault(c => I(c, "UID") == calUid) ?? cals.FirstOrDefault();
            gantt.Calendar.Holidays.Clear();
            void ReadDays(XElement? cx, GanttCalendar into)
            {
                if (cx?.Element(ns + "WeekDays") is not { } wds)
                {
                    return;
                }

                var days = WeekDays.None;
                bool any = false;
                foreach (var wd in wds.Elements(ns + "WeekDay"))
                {
                    int type = I(wd, "DayType");
                    bool working = I(wd, "DayWorking") == 1;
                    if (type is >= 1 and <= 7)
                    {
                        any = true;
                        if (working)
                        {
                            days |= RecurrenceRule.ToFlag((DayOfWeek)(type - 1));
                        }
                    }
                    else if (type == 0 && !working && wd.Element(ns + "TimePeriod") is { } tp && D(tp, "FromDate") is DateTime f)
                    {
                        var to = D(tp, "ToDate") ?? f;
                        for (var d = f.Date; d <= to.Date && (d - f.Date).TotalDays < 366; d = d.AddDays(1))
                        {
                            into.Holidays.Add(d);
                        }
                    }
                }

                if (any && days != WeekDays.None)
                {
                    into.WorkDays = days;
                }
            }

            ReadDays(calX, gantt.Calendar);
            gantt.Calendars.Clear();
            var byCal = new Dictionary<int, GanttCalendar>();
            foreach (var cx in cals.Where(c => c != calX && I(c, "IsBaseCalendar", 1) == 1))
            {
                var nc = new GanttCalendar { Name = V(cx, "Name") ?? "" };
                ReadDays(cx, nc);
                byCal[I(cx, "UID")] = nc;
                gantt.Calendars.Add(nc);
            }

            foreach (var (t, _, x) in built)
            {
                if (byCal.TryGetValue(I(x, "CalendarUID", -1), out var tc))
                {
                    t.SetCalendarSilently(tc);
                }
            }
        }
        finally
        {
            gantt.EndUpdate();
            gantt.EndUndoGroup();
        }
    }
}
