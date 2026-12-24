using System.Collections.ObjectModel;

namespace XUI.Scheduling;

public sealed class XAppointmentCollection : Collection<XAppointment>
{
    private readonly XScheduler _owner;
    private bool _bulk;

    internal XAppointmentCollection(XScheduler owner) => _owner = owner;

    public XAppointment Add(string subject, DateTime start, DateTime end, int label = 0)
    {
        var a = new XAppointment(subject, start, end) { Label = label };
        Add(a);
        return a;
    }

    public void AddRange(IEnumerable<XAppointment> items)
    {
        _bulk = true;
        try
        {
            foreach (var a in items)
            {
                Add(a);
            }
        }
        finally
        {
            _bulk = false;
            _owner.OnAppointmentsChanged();
        }
    }

    /// <summary>
    /// The appointment with an Id, or null.
    /// </summary>
    public XAppointment? Find(string id) => this.FirstOrDefault(a => a.Id == id);

    protected override void InsertItem(int index, XAppointment item)
    {
        item.Owner = _owner;
        base.InsertItem(index, item);
        if (!_bulk)
        {
            _owner.OnAppointmentsChanged();
        }
    }

    protected override void SetItem(int index, XAppointment item)
    {
        this[index].Owner = null;
        item.Owner = _owner;
        base.SetItem(index, item);
        _owner.OnAppointmentsChanged();
    }

    protected override void RemoveItem(int index)
    {
        var a = this[index];
        a.Owner = null;
        base.RemoveItem(index);
        _owner.OnAppointmentRemoved(a);
    }

    protected override void ClearItems()
    {
        foreach (var a in this)
        {
            a.Owner = null;
        }

        base.ClearItems();
        _owner.OnAppointmentRemoved(null);
    }
}
