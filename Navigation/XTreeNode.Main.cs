using System.Collections;
using System.ComponentModel;

namespace XUI.Navigation;

/// <summary>
/// A node of <see cref="XTreeView"/>.
/// </summary>
public partial class XTreeNode
{
    internal XTreeView? _tree;
    internal XTreeNode? _parent;
    private string _text;
    private bool _expanded;
    private bool _hasChildren;
    private bool _enabled = true;
    private bool _bold;
    private CheckState _check;
    private Image? _image;
    private string _glyph = "";
    private Color _fore;

    public XTreeNode(string text = "", string glyph = "")
    {
        _text = text;
        _glyph = glyph;
        Nodes = new XTreeNodeCollection(this);
    }

    public XTreeNodeCollection Nodes
 { get; }

    public XTreeNode? Parent => _parent;
    public XTreeView? TreeView => _tree ?? _parent?.TreeView;

    public object? Tag
 { get; set; }

    public string ToolTipText { get; set; } = "";
    public string Name { get; set; } = "";

    public string Text
    {
        get => _text;
        set
        {
            _text = value ?? "";
            Changed();
        }
    }

    public Image? Image
    {
        get => _image;
        set
        {
            _image = value;
            Changed();
        }
    }

    /// <summary>
    /// Icon-font glyph (character or hex code like "E8B7").
    /// </summary>
    [TypeConverter(typeof(XUI.Icons.GlyphNameConverter))]
    public string Glyph
    {
        get => _glyph;
        set
        {
            _glyph = value ?? "";
            Changed();
        }
    }

    public Color ForeColor
    {
        get => _fore;
        set
        {
            _fore = value;
            Changed();
        }
    }

    public bool Bold
    {
        get => _bold;
        set
        {
            _bold = value;
            Changed();
        }
    }

    public bool Enabled
    {
        get => _enabled;
        set
        {
            _enabled = value;
            Changed();
        }
    }

    /// <summary>
    /// Show an expander even without children (populate them in BeforeExpand: lazy loading).
    /// </summary>
    public bool HasChildren
    {
        get => _hasChildren || Nodes.Count > 0;
        set
        {
            _hasChildren = value;
            Structure();
        }
    }

    public bool IsExpanded
    {
        get => _expanded;
        set
        {
            if (value)
            {
                Expand();
            }
            else
            {
                Collapse();
            }
        }
    }

    public CheckState CheckState
    {
        get => _check;
        set
        {
            if (TreeView is { } tv)
            {
                tv.SetCheck(this, value, userAction: false);
            }
            else
            {
                SetCheckRaw(value);
            }
        }
    }

    public bool Checked
    {
        get => _check == CheckState.Checked;
        set => CheckState = value ? CheckState.Checked : CheckState.Unchecked;
    }

    internal bool SetCheckRaw(CheckState s)
    {
        _check = s;
        return true;
    }

    public int Level => _parent == null ? 0 : _parent.Level + 1;
    public int Index => (_parent?.Nodes ?? (IList<XTreeNode>?)TreeView?.Nodes)?.IndexOf(this) ?? -1;

    public string FullPath => _parent == null ? _text : _parent.FullPath + (TreeView?.PathSeparator ?? "\\") + _text;

    public IEnumerable<XTreeNode> Descendants()
    {
        foreach (var n in Nodes)
        {
            yield return n;
            foreach (var d in n.Descendants())
            {
                yield return d;
            }
        }
    }

    public void Expand()
    {
        if (_expanded || !HasChildren)
        {
            return;
        }

        var tree = TreeView;
        if (tree != null && !tree.RaiseBeforeExpand(this))
        {
            return;
        }

        _expanded = true;
        tree?.OnStructureChanged();
        tree?.RaiseAfterExpand(this, true);
    }

    public void Collapse()
    {
        if (!_expanded)
        {
            return;
        }

        _expanded = false;
        TreeView?.OnStructureChanged();
        TreeView?.RaiseAfterExpand(this, false);
    }

    public void Toggle()
    {
        if (_expanded)
        {
            Collapse();
        }
        else
        {
            Expand();
        }
    }

    public void ExpandAll()
    {
        Expand();
        foreach (var n in Nodes)
        {
            n.ExpandAll();
        }
    }

    public void CollapseAll()
    {
        foreach (var n in Nodes)
        {
            n.CollapseAll();
        }

        Collapse();
    }

    /// <summary>
    /// Expands ancestors and scrolls this node into view.
    /// </summary>
    public void EnsureVisible()
    {
        for (var p = _parent; p != null; p = p._parent)
        {
            if (!p._expanded)
            {
                p._expanded = true;
            }
        }

        TreeView?.OnStructureChanged();
        TreeView?.ScrollIntoView(this);
    }

    public void Remove()
    {
        if (_parent != null)
        {
            _parent.Nodes.Remove(this);
        }
        else
        {
            TreeView?.Nodes.Remove(this);
        }
    }

    private void Changed() => TreeView?.Invalidate();
    private void Structure() => TreeView?.OnStructureChanged();

    public override string ToString() => _text;
}
