using System.Collections.ObjectModel;

namespace XUI.Scheduling;

/// <summary>
/// Children of a task (or the chart's top-level tasks).
/// </summary>
public sealed class GanttTaskCollection : Collection<GanttTask>
{
    private readonly GanttTask? _parent;
    private XGantt? _owner;
    private bool _bulk;

    internal GanttTaskCollection(GanttTask parent) => _parent = parent;
    internal GanttTaskCollection(XGantt owner) => _owner = owner;

    private XGantt? Owner => _owner ?? _parent?.Owner;

    public GanttTask Add(string name, DateTime start, int duration)
    {
        var t = new GanttTask(name, start, duration);
        Add(t);
        return t;
    }

    public void AddRange(IEnumerable<GanttTask> tasks)
    {
        _bulk = true;
        try
        {
            foreach (var t in tasks)
            {
                Add(t);
            }
        }
        finally
        {
            _bulk = false;
            Owner?.OnTasksChanged(true);
        }
    }

    internal void Attach(GanttTask t, XGantt? owner)
    {
        t.Owner = owner;
        foreach (var c in t.Children)
        {
            Attach(c, owner);
        }
    }

    protected override void InsertItem(int index, GanttTask item)
    {
        if (item.Parent != null || item.Owner != null && Owner != null && Owner.Tasks.Contains(item))
        {
            throw new InvalidOperationException("The task already belongs to an outline; remove it first.");
        }

        if (_parent != null && (item == _parent || item.IsAncestorOf(_parent)))
        {
            throw new InvalidOperationException("A task can't contain itself.");
        }

        item.Parent = _parent;
        Attach(item, Owner);
        base.InsertItem(index, item);
        if (!_bulk)
        {
            Owner?.OnTasksChanged(true);
        }
    }

    protected override void SetItem(int index, GanttTask item)
    {
        RemoveAt(index);
        Insert(index, item);
    }

    protected override void RemoveItem(int index)
    {
        var t = this[index];
        var owner = Owner;
        base.RemoveItem(index);
        t.Parent = null;
        Attach(t, null);
        owner?.OnTaskRemoved(t);
    }

    protected override void ClearItems()
    {
        var owner = Owner;
        foreach (var t in this)
        {
            t.Parent = null;
            Attach(t, null);
        }

        base.ClearItems();
        owner?.OnTaskRemoved(null);
    }
}
