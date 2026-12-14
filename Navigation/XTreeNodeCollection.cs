using System.Collections;
using System.Collections.ObjectModel;

namespace XUI.Navigation;

/// <summary>
/// Child nodes; keeps Parent / TreeView links in sync.
/// </summary>
public sealed class XTreeNodeCollection : Collection<XTreeNode>
{
    private readonly XTreeNode? _owner;
    private readonly XTreeView? _tree;

    internal XTreeNodeCollection(XTreeNode owner) => _owner = owner;
    internal XTreeNodeCollection(XTreeView tree) => _tree = tree;

    private XTreeView? Tree => _tree ?? _owner?.TreeView;

    public XTreeNode Add(string text, string glyph = "")
    {
        var n = new XTreeNode(text, glyph);
        Add(n);
        return n;
    }

    public void AddRange(IEnumerable<XTreeNode> nodes)
    {
        foreach (var n in nodes)
        {
            Add(n);
        }
    }

    public XTreeNode? Find(string name) => this.FirstOrDefault(n => n.Name == name || n.Text == name);

    protected override void InsertItem(int index, XTreeNode item)
    {
        item.Remove();
        item._parent = _owner;
        item._tree = _tree;
        base.InsertItem(index, item);
        Tree?.OnStructureChanged();
    }

    protected override void RemoveItem(int index)
    {
        var n = this[index];
        base.RemoveItem(index);
        n._parent = null;
        n._tree = null;
        Tree?.OnNodeRemoved(n);
    }

    protected override void SetItem(int index, XTreeNode item)
    {
        RemoveItem(index);
        InsertItem(index, item);
    }

    protected override void ClearItems()
    {
        foreach (var n in this)
        {
            n._parent = null;
            n._tree = null;
        }

        base.ClearItems();
        Tree?.OnNodeRemoved(null);
    }
}
