using System.Collections.ObjectModel;
using System.ComponentModel;

namespace XUI.Notifications;

/// <summary>
/// The notification history shared by an <see cref="XAlertManager"/>, <see cref="XNotificationCenter"/>s and
/// <see cref="XNotificationBell"/>s: newest first, read / unread, a size cap.
/// </summary>
[ToolboxItem(true), DefaultEvent(nameof(Changed))]
[Description("Notification history shared by the alert manager, notification centers and bells.")]
[Designer(typeof(XUI.Design.XComponentSmartTagDesigner))]
[XUI.Design.SmartTag("MaxItems")]
public class XNotificationStore : Component
{
    private readonly ObservableCollection<XAlert> _items = [];
    private int _max = 200;

    public XNotificationStore()
    {
        _items.CollectionChanged += (_, _) => OnChanged();
    }

    public XNotificationStore(IContainer container) : this() => container.Add(this);

    /// <summary>
    /// Raised when items are added, removed, read or edited.
    /// </summary>
    public event EventHandler? Changed;

    private void OnChanged() => Changed?.Invoke(this, EventArgs.Empty);

    [Browsable(false)]
    public IReadOnlyList<XAlert> Items => _items;

    [Browsable(false)]
    public int UnreadCount => _items.Count(a => !a.IsRead);

    [Category("Behavior"), DefaultValue(200), Description("The oldest notifications are dropped past this many.")]
    public int MaxItems
    {
        get => _max;
        set
        {
            _max = Math.Max(1, value);
            Trim();
        }
    }

    /// <summary>
    /// Adds a notification at the top (newest first).
    /// </summary>
    public XAlert Add(XAlert a)
    {
        if (_items.Contains(a))
        {
            return a;
        }

        a.Changed += ItemChanged;
        _items.Insert(0, a);
        Trim();
        return a;
    }

    public XAlert Add(
        string caption,
        string text = "",
        AlertSeverity severity = AlertSeverity.Info) => Add(new XAlert(caption, text, severity));

    public void Remove(XAlert a)
    {
        if (_items.Remove(a))
        {
            a.Changed -= ItemChanged;
        }
    }

    public void Clear()
    {
        foreach (var a in _items)
        {
            a.Changed -= ItemChanged;
        }

        _items.Clear();
    }

    public void MarkAllRead()
    {
        foreach (var a in _items.ToList())
        {
            a.Changed -= ItemChanged;
            a.IsRead = true;
            a.Changed += ItemChanged;
        }

        OnChanged();
    }

    private void ItemChanged(object? s, EventArgs e) => OnChanged();

    private void Trim()
    {
        while (_items.Count > _max)
        {
            Remove(_items[^1]);
        }
    }
}
