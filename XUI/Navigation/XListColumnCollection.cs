using System.Collections;
using System.Collections.ObjectModel;

namespace XUI.Navigation;

public sealed class XListColumnCollection : Collection<XListColumn>
{
    private readonly IColumnHost _host;

    internal XListColumnCollection(IColumnHost host) => _host = host;

    public XListColumn Add(string text, string fieldName = "", int width = 120)
    {
        var c = new XListColumn(text, fieldName, width);
        Add(c);
        return c;
    }

    public void AddRange(IEnumerable<XListColumn> columns)
    {
        foreach (var c in columns)
        {
            Add(c);
        }
    }

    public XListColumn? this[string fieldOrText] => this.FirstOrDefault(c => c.FieldName == fieldOrText) ?? this.FirstOrDefault(c => c.Text == fieldOrText);

    protected override void InsertItem(int index, XListColumn item)
    {
        item.Host = _host;
        base.InsertItem(index, item);
        _host.OnColumnsChanged();
    }

    protected override void SetItem(int index, XListColumn item)
    {
        item.Host = _host;
        base.SetItem(index, item);
        _host.OnColumnsChanged();
    }

    protected override void RemoveItem(int index)
    {
        this[index].Host = null;
        base.RemoveItem(index);
        _host.OnColumnsChanged();
    }

    protected override void ClearItems()
    {
        foreach (var c in this)
        {
            c.Host = null;
        }

        base.ClearItems();
        _host.OnColumnsChanged();
    }
}
