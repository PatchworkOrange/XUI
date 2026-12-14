using System.Data;

namespace XUI.Charts;

/// <summary>
/// A node of a treemap: a leaf with a value, or a group whose value is the sum of its children.
/// </summary>
public sealed class TreemapNode(string name, double value = 0)
{
    public string Name { get; set; } = name ?? "";

    private double _value = value;

    /// <summary>
    /// The leaf's value; groups report the sum of their children.
    /// </summary>
    public double Value
    {
        get => Children.Count > 0 ? Children.Sum(c => c.Value) : _value;
        set => _value = value;
    }

    public List<TreemapNode> Children { get; } = [];

    public TreemapNode? Parent
 { get; internal set; }

    public object? Tag
 { get; set; }

    public bool IsLeaf => Children.Count == 0;

    /// <summary>
    /// "Band / Drums".
    /// </summary>
    public string Path => Parent == null || Parent.Parent == null ? Name : Parent.Path + " / " + Name;

    public TreemapNode Add(string name, double value = 0)
    {
        var n = new TreemapNode(name, value) { Parent = this };
        Children.Add(n);
        return n;
    }

    public override string ToString() => $"{Name} ({Value})";
}
