using System.Collections;

namespace XUI.Pivot;

/// <summary>
/// A value of a row or column field (or a tree's root, the grand total). Children are in display order.
/// </summary>
public sealed class PivotNode
{
    internal readonly Dictionary<object, PivotNode> _map = [];
    internal readonly List<int> _rows = [];
    internal List<PivotNode> _all = []; // every child, before TopCount trimming
    private static readonly object NullKey = new();

    internal PivotNode(PivotField? field, object? value, PivotNode? parent, int id)
    {
        Field = field;
        Value = value;
        Parent = parent;
        Id = id;
        Level = parent == null ? -1 : parent.Level + 1;
        Text = field == null ? "Grand Total" : field.FormatValue(value);
        Path = parent == null ? "" : parent.Path + "\u001F" + Text;
    }

    public PivotField? Field
 { get; }

    public object? Value
 { get; }

    /// <summary>
    /// The header text ("Q3", "Austin", "Grand Total").
    /// </summary>
    public string Text
 { get; }

    public PivotNode? Parent
 { get; }

    /// <summary>
    /// -1 for the root (grand total), 0 for the outermost field.
    /// </summary>
    public int Level
 { get; }

    /// <summary>
    /// A stable key ("2026\u001FQ3") used for expand / collapse state.
    /// </summary>
    public string Path
 { get; }

    public List<PivotNode> Children { get; } = [];
    public bool IsRoot => Parent == null;
    public bool Expanded { get; internal set; } = true;

    /// <summary>
    /// How many source rows fall under this value.
    /// </summary>
    public int RowCount => _rows.Count;

    internal int Id
 { get; }

    /// <summary>
    /// The values from the outermost field down to this one.
    /// </summary>
    public object?[] Values
    {
        get
        {
            var l = new List<object?>();
            for (var n = this; n is { IsRoot: false }; n = n.Parent)
            {
                l.Insert(0, n.Value);
            }

            return [.. l];
        }
    }

    internal PivotNode Child(PivotField f, object? value, ref int nextId)
    {
        var key = value ?? NullKey;
        if (!_map.TryGetValue(key, out var c))
        {
            _map[key] = c = new PivotNode(f, value, this, nextId++);
            _all.Add(c);
        }

        return c;
    }

    public IEnumerable<PivotNode> Descendants()
    {
        foreach (var c in Children)
        {
            yield return c;
            foreach (var d in c.Descendants())
            {
                yield return d;
            }
        }
    }

    public override string ToString() => Path.Replace('\u001F', '/');
}
