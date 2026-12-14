using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace XUI.Scheduling;

/// <summary>
/// Scheduling for <see cref="XGantt"/>: numbers the outline, places auto-scheduled tasks as soon as their
/// predecessors allow (forward pass, honoring "start no earlier than"), rolls summaries up, and finds slack and the
/// critical path (backward pass). All arithmetic is in working days of the calendar.
/// </summary>
public static partial class GanttEngine
{
    /// <summary>
    /// Every task of the outline, depth first (the Id order).
    /// </summary>
    public static List<GanttTask> Flatten(IEnumerable<GanttTask> roots)
    {
        var list = new List<GanttTask>();
        void Walk(IEnumerable<GanttTask> ts)
        {
            foreach (var t in ts)
            {
                list.Add(t);
                Walk(t.Children);
            }
        }

        Walk(roots);
        return list;
    }

    /// <summary>
    /// A link the engine uses: both ends are plain tasks (not summaries) and differ.
    /// </summary>
    internal static bool IsActive(GanttDependency d) => d.Predecessor != d.Successor && !d.Predecessor.IsSummary && !d.Successor.IsSummary;

    public static void Schedule(IList<GanttTask> roots, IList<GanttDependency> deps, GanttCalendar cal)
    {
        // outline numbers
        int id = 1;
        void Number(IList<GanttTask> ts, string prefix)
        {
            for (int i = 0; i < ts.Count; i++)
            {
                var t = ts[i];
                t.Id = id++;
                t.Wbs = prefix + (i + 1).ToString(CultureInfo.InvariantCulture);
                Number(t.Children, t.Wbs + ".");
            }
        }

        Number(roots, "");

        var all = Flatten(roots);
        var leaves = all.Where(t => !t.IsSummary).ToList();
        var active = deps.Where(IsActive).ToList();
        var preds = active.ToLookup(d => d.Successor);
        var succs = active.ToLookup(d => d.Predecessor);
        var order = TopologicalOrder(leaves, active);

        // forward pass (each task counts days in its own calendar; split tasks span their pauses too)
        foreach (var t in order)
        {
            var tc = CalendarOf(t, cal);
            DateTime start = t.Start;
            if (!t.Manual)
            {
                if (preds[t].Any())
                {
                    DateTime es = DateTime.MinValue;
                    foreach (var d in preds[t])
                    {
                        var s = EarliestStart(d, t.Span, cal, tc);
                        if (s > es)
                        {
                            es = s;
                        }
                    }

                    if (t.StartConstraint is DateTime c && c > es)
                    {
                        es = c;
                    }

                    start = es;
                }

                start = tc.NextWorkDay(start);
            }
            else if (t.Duration > 0)
            {
                start = start.Date;
            }

            var segments = Segments(t, start, tc);
            t.SetSegments(segments);
            t.SetComputed(start, t.Duration > 0 ? segments[^1].End : start);
        }

        // summaries, bottom up
        for (int i = all.Count - 1; i >= 0; i--)
        {
            var t = all[i];
            if (!t.IsSummary)
            {
                continue;
            }

            var s = t.Children.Min(c => c.Start);
            var e = t.Children.Max(c => c.IsMilestone ? c.Start.AddDays(1) : c.End);
            t.SetComputed(s, e);
            t.SetDurationSilently(cal.WorkDaysBetween(s, e));
            double work = 0;
            double done = 0;
            foreach (var c in t.Children)
            {
                double w = Math.Max(1, c.Duration);
                work += w;
                done += w * c.Progress / 100.0;
            }

            t.SetProgressSilently(work > 0 ? (int)Math.Round(done * 100 / work) : 0);
        }

        // backward pass: late dates, slack, critical path
        if (leaves.Count == 0)
        {
            return;
        }

        var projectEnd = leaves.Max(t => t.End);
        var lateStart = new Dictionary<GanttTask, DateTime>();
        var lateEnd = new Dictionary<GanttTask, DateTime>();
        for (int i = order.Count - 1; i >= 0; i--)
        {
            var t = order[i];
            DateTime le = projectEnd;
            foreach (var d in succs[t])
            {
                if (!lateStart.TryGetValue(d.Successor, out var sls))
                {
                    continue;
                }

                var sle = lateEnd[d.Successor];
                var tcal = CalendarOf(t, cal);
                DateTime limit = d.Type switch
                {
                    GanttLinkType.FinishToStart => cal.AddWorkDays(sls, -d.Lag),
                    GanttLinkType.FinishToFinish => cal.AddWorkDays(sle, -d.Lag),
                    GanttLinkType.StartToStart => tcal.EndOf(cal.AddWorkDays(sls, -d.Lag), t.Span),
                    _ => tcal.EndOf(cal.AddWorkDays(sle, -d.Lag), t.Span),
                };
                if (limit < le)
                {
                    le = limit;
                }
            }

            var own = CalendarOf(t, cal);
            var ls = own.StartFor(le, t.Span);
            if (t.Duration > 0)
            {
                ls = own.NextWorkDay(ls);
            }

            lateEnd[t] = le;
            lateStart[t] = ls;
            int slack = own.WorkDaysBetween(t.Start, ls);
            t.TotalSlack = slack;
            t.IsCritical = slack <= 0;
        }

        for (int i = all.Count - 1; i >= 0; i--)
        {
            var t = all[i];
            if (!t.IsSummary)
            {
                continue;
            }

            t.TotalSlack = t.Children.Min(c => c.TotalSlack);
            t.IsCritical = t.Children.Any(c => c.IsCritical);
        }
    }

    /// <summary>
    /// The calendar a task counts its days in: its own, else the chart's.
    /// </summary>
    public static GanttCalendar CalendarOf(GanttTask t, GanttCalendar chart) => t.Calendar ?? chart;

    /// <summary>
    /// The working parts of a task that starts on <paramref name="start"/>: one part, or one per split, each pause
    /// skipping its length in working days. Ends are exclusive.
    /// </summary>
    public static List<(DateTime Start, DateTime End)> Segments(GanttTask t, DateTime start, GanttCalendar cal)
    {
        var list = new List<(DateTime, DateTime)>();
        if (t.Duration <= 0 || t.IsSummary)
        {
            list.Add((start, t.Duration <= 0 ? start : cal.EndOf(start, t.Duration)));
            return list;
        }

        int done = 0;
        var s = cal.NextWorkDay(start);
        foreach (var sp in t.IsSplit ? t.Splits : [])
        {
            if (sp.After <= done || sp.After >= t.Duration)
            {
                continue;
            }

            var e = cal.EndOf(s, sp.After - done);
            list.Add((s, e));
            done = sp.After;
            s = cal.NextWorkDay(cal.AddWorkDays(cal.NextWorkDay(e), sp.Length));
        }

        list.Add((s, cal.EndOf(s, t.Duration - done)));
        if (t.Manual)
        {
            list[0] = (start.Date, list[0].Item2);
        }

        return list;
    }

    /// <summary>
    /// The earliest start a link allows its successor (spanning <paramref name="duration"/> working days).
    /// </summary>
    public static DateTime EarliestStart(GanttDependency d, int duration, GanttCalendar cal) => EarliestStart(d, duration, cal, cal);

    /// <summary>
    /// The earliest start a link allows its successor: the lag counts in the chart calendar <paramref name="cal"/>,
    /// the successor's own length in <paramref name="successorCal"/>.
    /// </summary>
    public static DateTime EarliestStart(GanttDependency d, int duration, GanttCalendar cal, GanttCalendar successorCal)
    {
        var p = d.Predecessor;
        var pEnd = p.IsMilestone ? p.Start : p.End;
        return d.Type switch
        {
            GanttLinkType.FinishToStart => cal.AddWorkDays(pEnd, d.Lag),
            GanttLinkType.StartToStart => cal.AddWorkDays(p.Start, d.Lag),
            GanttLinkType.FinishToFinish => successorCal.StartFor(cal.AddWorkDays(pEnd, d.Lag), duration),
            _ => successorCal.StartFor(cal.AddWorkDays(p.Start, d.Lag), duration),
        };
    }

    /// <summary>
    /// Kahn's algorithm; tasks caught in a cycle are appended in outline order.
    /// </summary>
    private static List<GanttTask> TopologicalOrder(List<GanttTask> tasks, List<GanttDependency> deps)
    {
        var indeg = tasks.ToDictionary(t => t, _ => 0);
        foreach (var d in deps)
        {
            if (indeg.ContainsKey(d.Successor) && indeg.ContainsKey(d.Predecessor))
            {
                indeg[d.Successor]++;
            }
        }

        var succs = deps.ToLookup(d => d.Predecessor);
        var queue = new Queue<GanttTask>(tasks.Where(t => indeg[t] == 0));
        var order = new List<GanttTask>(tasks.Count);
        while (queue.Count > 0)
        {
            var t = queue.Dequeue();
            order.Add(t);
            foreach (var d in succs[t])
            {
                if (indeg.ContainsKey(d.Successor) && --indeg[d.Successor] == 0)
                {
                    queue.Enqueue(d.Successor);
                }
            }
        }

        if (order.Count < tasks.Count)
        {
            order.AddRange(tasks.Where(t => !order.Contains(t)));
        }

        return order;
    }

    /// <summary>
    /// Whether adding predecessor → successor would close a loop (directly or through summaries).
    /// </summary>
    public static bool WouldCycle(IEnumerable<GanttDependency> deps, GanttTask predecessor, GanttTask successor)
    {
        if (predecessor == successor || predecessor.IsAncestorOf(successor) || successor.IsAncestorOf(predecessor))
        {
            return true;
        }

        var succs = deps.ToLookup(d => d.Predecessor);
        var seen = new HashSet<GanttTask>();
        var stack = new Stack<GanttTask>();
        stack.Push(successor);
        while (stack.Count > 0)
        {
            var t = stack.Pop();
            if (t == predecessor)
            {
                return true;
            }

            if (!seen.Add(t))
            {
                continue;
            }

            foreach (var d in succs[t])
            {
                stack.Push(d.Successor);
            }
        }

        return false;
    }

    #region Predecessor text

    /// <summary>
    /// "3", "3SS", "4FS+2d", "5FF-1d", joined with ", " — the Predecessors column text.
    /// </summary>
    public static string FormatPredecessors(GanttTask t, IEnumerable<GanttDependency> deps)
    {
        var sb = new StringBuilder();
        foreach (var d in deps.Where(d => d.Successor == t).OrderBy(d => d.Predecessor.Id))
        {
            if (sb.Length > 0)
            {
                sb.Append(", ");
            }

            sb.Append(d.Predecessor.Id.ToString(CultureInfo.InvariantCulture));
            if (d.Type != GanttLinkType.FinishToStart || d.Lag != 0)
            {
                sb.Append(GanttDependency.Code(d.Type));
            }

            if (d.Lag != 0)
            {
                sb.Append(d.Lag.ToString("+0;-0", CultureInfo.InvariantCulture)).Append('d');
            }
        }

        return sb.ToString();
    }

    [GeneratedRegex(@"^\s*(\d+)\s*(FS|SS|FF|SF)?\s*(?:([+-])\s*(\d+)\s*(d|day|days|w|wk|wks|week|weeks)?)?\s*$", RegexOptions.IgnoreCase)]
    private static partial Regex PredRegex();

    /// <summary>
    /// Parses Predecessors text into (row id, type, lag) items; returns false (with the bad part) on a syntax error.
    /// </summary>
    public static bool TryParsePredecessors(string text, out List<(int Id, GanttLinkType Type, int Lag)> items, out string error)
    {
        items = [];
        error = "";
        foreach (var raw in (text ?? "").Split([',', ';'], StringSplitOptions.RemoveEmptyEntries))
        {
            var m = PredRegex().Match(raw);
            if (!m.Success)
            {
                error = raw.Trim();
                return false;
            }

            int id = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var type = m.Groups[2].Value.ToUpperInvariant() switch
            {
                "SS" => GanttLinkType.StartToStart,
                "FF" => GanttLinkType.FinishToFinish,
                "SF" => GanttLinkType.StartToFinish,
                _ => GanttLinkType.FinishToStart,
            };
            int lag = 0;
            if (m.Groups[4].Success)
            {
                lag = int.Parse(m.Groups[4].Value, CultureInfo.InvariantCulture);
                if (m.Groups[5].Value.StartsWith('w') || m.Groups[5].Value.StartsWith('W'))
                {
                    lag *= 5;
                }

                if (m.Groups[3].Value == "-")
                {
                    lag = -lag;
                }
            }

            items.Add((id, type, lag));
        }

        return true;
    }

    /// <summary>
    /// Parses a duration: "5", "5d", "2w" (5 working days each), "0" or "milestone".
    /// </summary>
    public static bool TryParseDuration(string text, out int days)
    {
        days = 0;
        var s = (text ?? "").Trim().ToLowerInvariant();
        if (s is "m" or "milestone")
        {
            return true;
        }

        int mult = 1;
        foreach (var suffix in new[] { "days", "day", "d", "weeks", "week", "wks", "wk", "w" })
        {
            if (s.EndsWith(suffix, StringComparison.Ordinal))
            {
                mult = suffix.StartsWith('w') ? 5 : 1;
                s = s[..^suffix.Length].Trim();
                break;
            }
        }

        if (!double.TryParse(s, NumberStyles.Float, CultureInfo.CurrentCulture, out var v)
            && !double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v))
        {
            return false;
        }

        if (v < 0 || v > 10000)
        {
            return false;
        }

        days = (int)Math.Round(v * mult);
        return true;
    }

    #endregion
}
