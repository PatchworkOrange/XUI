using System.Collections.ObjectModel;

namespace XUI.Pivot;

/// <summary>
/// The pivot's fields (in any area).
/// </summary>
public sealed class PivotFieldCollection : Collection<PivotField>
{
    private readonly XPivotGrid _owner;

    internal PivotFieldCollection(XPivotGrid owner) => _owner = owner;

    public PivotField? this[string fieldName] => this.FirstOrDefault(f => string.Equals(
        f.FieldName,
        fieldName,
        StringComparison.OrdinalIgnoreCase))
        ?? this.FirstOrDefault(f => string.Equals(f.Site?.Name, fieldName, StringComparison.OrdinalIgnoreCase));

    public PivotField Add(string fieldName, PivotArea area = PivotArea.Hidden, string? caption = null)
    {
        var f = new PivotField(fieldName, area, caption);
        Add(f);
        return f;
    }

    public void AddRange(params PivotField[] fields)
    {
        _owner.BeginUpdate();
        foreach (var f in fields)
        {
            Add(f);
        }

        _owner.EndUpdate();
    }

    /// <summary>
    /// The fields of one area in display order.
    /// </summary>
    public List<PivotField> InArea(PivotArea area) =>
        this
            .Select((f, i) => (f, i))
            .Where(x => x.f.Area == area)
            .OrderBy(x => x.f.AreaIndex < 0 ? int.MaxValue : x.f.AreaIndex)
            .ThenBy(x => x.i)
            .Select(x => x.f)
            .ToList();

    protected override void InsertItem(int index, PivotField item)
    {
        base.InsertItem(index, item);
        item._owner = _owner;
        _owner.OnFieldsStructureChanged();
    }

    protected override void RemoveItem(int index)
    {
        this[index]._owner = null;
        base.RemoveItem(index);
        _owner.OnFieldsStructureChanged();
    }

    protected override void SetItem(int index, PivotField item)
    {
        this[index]._owner = null;
        base.SetItem(index, item);
        item._owner = _owner;
        _owner.OnFieldsStructureChanged();
    }

    protected override void ClearItems()
    {
        foreach (var f in this)
        {
            f._owner = null;
        }

        base.ClearItems();
        _owner.OnFieldsStructureChanged();
    }
}
