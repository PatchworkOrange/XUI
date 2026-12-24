namespace XUI.Navigation;

public partial class XTreeNode
{
    private Dictionary<string, object?>? _fields;
    private List<object?>? _values;

    /// <summary>
    /// Values for the columns after the tree column, by position (used when the node isn't data-bound).
    /// </summary>
    public List<object?> Values => _values ??= [];

    /// <summary>
    /// A value by column FieldName (takes precedence over Tag and Values).
    /// </summary>
    public object? this[string field]
    {
        get => _fields != null && _fields.TryGetValue(field, out var v) ? v : null;
        set
        {
            (_fields ??= [])[field] = value;
            TreeView?.Invalidate();
        }
    }

    internal void CopyFieldsTo(XTreeNode other)
    {
        if (_fields != null)
        {
            foreach (var (k, v) in _fields)
            {
                other[k] = v;
            }
        }
    }

    internal bool TryGetField(string field, out object? value)
    {
        value = null;
        return _fields != null && _fields.TryGetValue(field, out value);
    }
}
