using System.ComponentModel;

namespace XUI.Scheduling;

public partial class XGantt
{
    #region Undo / redo

    private readonly List<Memento> _undo = [];

    private readonly List<Memento> _redo = [];
    private int _undoLimit = 100;
    private int _groupDepth;
    private Memento? _groupStart;
    private bool _restoring;

    /// <summary>
    /// Raised when something is recorded, undone or redone (refresh Undo / Redo buttons here).
    /// </summary>
    public event EventHandler? UndoStackChanged;

    [Category("Behavior"), DefaultValue(100), Description("How many steps Undo can go back (0 turns undo off).")]
    public int UndoLimit
    {
        get => _undoLimit;
        set
        {
            _undoLimit = Math.Max(0, value);
            TrimUndo();
        }
    }

    [Browsable(false)]
    public bool CanUndo => _undo.Count > 0;

    [Browsable(false)]
    public bool CanRedo => _redo.Count > 0;

    /// <summary>
    /// What Undo would undo ("Move Drums", "Link"…), or "" when nothing.
    /// </summary>
    [Browsable(false)]
    public string UndoText => _undo.Count > 0 ? _undo[^1].Label : "";

    [Browsable(false)]
    public string RedoText => _redo.Count > 0 ? _redo[^1].Label : "";

    private Memento CaptureState(string label)
    {
        var tasks = GanttEngine.Flatten(Tasks);
        var list = tasks
            .Select(t => (t, t.Parent, t.Name, t.Notes, t.Start, t.Duration, t.Progress, t.ColorSlot, t.Manual, t.StartConstraint, t.BaselineStart, t.BaselineEnd, t.Expanded, t.Resources.ToArray()))
            .ToList();
        var links = _deps.Select(d => (d.Predecessor, d.Successor, d.Type, d.Lag)).ToList();
        var res = Resources.ToArray();
        var extras = tasks.Select(t => t.CaptureExtra()).ToList();
        var chartCal = (Calendar.Name, Calendar.WorkDays, Calendar.Holidays.Order().ToArray());
        // a cheap fingerprint to skip recording steps that changed nothing
        var sig = string.Join(
            "|",
            list.Select(x => $"{x.t.GetHashCode()}:{x.Parent?.GetHashCode()}:{x.Name}:{x.Notes.Length}:{x.Start.Ticks}:{x.Duration}:{x.Progress}:{x.ColorSlot}:{x.Manual}:{x.StartConstraint?.Ticks}:{x.BaselineStart?.Ticks}:{x.BaselineEnd?.Ticks}:{string.Join(",", x.Item14.Select(r => r.GetHashCode()))}"))
            + "#" + string.Join(
                "|",
                links.Select(l => $"{l.Predecessor.GetHashCode()}>{l.Successor.GetHashCode()}:{l.Type}:{l.Lag}")) + "#" + string.Join(
                    ",",
                    res.Select(r => r.GetHashCode()))
            + "#" + string.Join("|", extras.Select(x => x.Signature)) + "#" + chartCal.WorkDays + string.Join(
                ",",
                chartCal.Item3.Select(d => d.Ticks));
        return new Memento
        {
            Label = label,
            Tasks = list,
            Links = links,
            Resources = res,
            Extras = extras,
            ChartCalendar = chartCal,
            Signature = sig
        };
    }

    /// <summary>
    /// Groups the changes that follow into one undo step until <see cref="EndUndoGroup"/>. Built-in commands do this
    /// themselves; call it around your own changes to tasks (setting properties directly) to make them undoable.
    /// </summary>
    public void BeginUndoGroup(string label)
    {
        if (_restoring)
        {
            return;
        }

        if (_groupDepth++ == 0)
        {
            _groupStart = CaptureState(label);
        }
    }

    public void EndUndoGroup()
    {
        if (_restoring || _groupDepth == 0)
        {
            return;
        }

        if (--_groupDepth > 0 || _groupStart == null)
        {
            return;
        }

        var start = _groupStart;
        _groupStart = null;
        if (_undoLimit == 0 || CaptureState("").Signature == start.Signature)
        {
            return;
        }

        _undo.Add(start);
        _redo.Clear();
        TrimUndo();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    private UndoScope Undoable(string label)
    {
        BeginUndoGroup(label);
        return new UndoScope(this);
    }

    private void TrimUndo()
    {
        while (_undo.Count > _undoLimit)
        {
            _undo.RemoveAt(0);
        }
    }

    public void ClearUndo()
    {
        _undo.Clear();
        _redo.Clear();
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Undoes the last change (Ctrl+Z). Returns false when there is nothing to undo.
    /// </summary>
    public bool Undo() => Step(_undo, _redo);

    /// <summary>
    /// Redoes the last undone change (Ctrl+Y / Ctrl+Shift+Z).
    /// </summary>
    public bool Redo() => Step(_redo, _undo);

    private bool Step(List<Memento> from, List<Memento> to)
    {
        if (from.Count == 0 || _groupDepth > 0)
        {
            return false;
        }

        CancelEdit();
        if (_drag != DragKind.None)
        {
            EndDrag(false);
        }

        var m = from[^1];
        from.RemoveAt(from.Count - 1);
        var now = CaptureState(m.Label);
        to.Add(now);
        Restore(m);
        UndoStackChanged?.Invoke(this, EventArgs.Empty);
        return true;
    }

    private void Restore(Memento m)
    {
        _restoring = true;
        BeginUpdate();
        _moving = true;
        try
        {
            // take every collection apart (current and remembered tasks), then rebuild the outline depth first
            var everyone = GanttEngine.Flatten(Tasks).Concat(m.Tasks.Select(x => x.Task)).Distinct().ToList();
            foreach (var t in everyone)
            {
                t.Children.Clear();
            }

            Tasks.Clear();
            foreach (var x in m.Tasks)
            {
                var list = x.Parent?.Children ?? Tasks;
                list.Add(x.Task);
                var t = x.Task;
                t.SetNameSilently(x.Name, x.Notes);
                t.SetComputed(x.Start, t.End);
                t.SetDurationSilently(x.Duration);
                t.SetProgressSilently(x.Progress);
                t.SetMiscSilently(x.Color, x.Manual, x.Expanded, x.BaseStart, x.BaseEnd);
                t.SetConstraintSilently(x.Constraint);
                t.Resources.Clear();
                t.Resources.AddRange(x.Resources);
            }

            for (int i = 0; i < m.Tasks.Count; i++)
            {
                m.Tasks[i].Task.RestoreExtra(m.Extras[i]);
            }

            Calendar.WorkDays = m.ChartCalendar.Days;
            Calendar.Holidays.Clear();
            Calendar.Holidays.UnionWith(m.ChartCalendar.Holidays);
            _deps.Clear();
            foreach (var l in m.Links)
            {
                _deps.Add(new GanttDependency(l.P, l.S, l.Type, l.Lag));
            }

            Resources.Clear();
            foreach (var r in m.Resources)
            {
                Resources.Add(r);
            }

            var alive = new HashSet<GanttTask>(m.Tasks.Select(x => x.Task));
            _selection.RemoveAll(t => !alive.Contains(t));
            if (_focused != null && !alive.Contains(_focused))
            {
                _focused = _selection.LastOrDefault();
            }

            _selLink = null;
        }
        finally
        {
            _moving = false;
            EndUpdate();
            _restoring = false;
        }

        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    #endregion
}
