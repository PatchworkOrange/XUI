namespace XUI.Design;

internal sealed partial class OutlineEditorDialog : Form
{
    private readonly IOutlineSpec _spec = null!;

    public string OutlineResult { get; private set; } = "";

    public OutlineEditorDialog()
    {
        InitializeComponent();
    }

    public OutlineEditorDialog(string outline, IOutlineSpec spec)
        : this()
    {
        _spec = spec;
        Text = spec.Title;
        _addChild.Enabled = spec.MaxDepth > 1;
        Build(outline);
    }

    private void AddRootButton_Click(object? sender, EventArgs e)
    {
        AddNode(root: true);
    }

    private void AddChildButton_Click(object? sender, EventArgs e)
    {
        AddNode(root: false);
    }

    private void DeleteButton_Click(object? sender, EventArgs e)
    {
        _tree.SelectedNode?.Remove();
    }

    private void UpButton_Click(object? sender, EventArgs e)
    {
        MoveNode(-1);
    }

    private void DownButton_Click(object? sender, EventArgs e)
    {
        MoveNode(1);
    }

    private void OkButton_Click(object? sender, EventArgs e)
    {
        OutlineResult = Serialize();
    }

    private void Tree_AfterSelect(object? sender, TreeViewEventArgs e)
    {
        _grid.SelectedObject = _tree.SelectedNode?.Tag;
        _addChild.Enabled = _spec.MaxDepth > 1 && (_tree.SelectedNode?.Level ?? 0) < _spec.MaxDepth - 1;
    }

    private void Tree_AfterLabelEdit(object? sender, NodeLabelEditEventArgs e)
    {
        if (e.Node?.Tag is OutlineModel outlineModel && e.Label != null)
        {
            outlineModel.Text = e.Label;
        }
    }

    private void Grid_PropertyValueChanged(object? sender, PropertyValueChangedEventArgs e)
    {
        TreeNode? selectedNode = _tree.SelectedNode;
        if (selectedNode != null && selectedNode.Tag is OutlineModel outlineModel)
        {
            selectedNode.Text = outlineModel.Text;
        }
    }

    private void Build(string outline)
    {
        _tree.BeginUpdate();
        foreach (ONode item in _spec.Parse(outline))
        {
            _tree.Nodes.Add(ToTreeNode(item));
        }

        _tree.ExpandAll();
        _tree.EndUpdate();
        if (_tree.Nodes.Count > 0)
        {
            _tree.SelectedNode = _tree.Nodes[0];
        }
    }

    private static TreeNode ToTreeNode(ONode n)
    {
        TreeNode treeNode = new TreeNode(n.Model.Text)
        {
            Tag = n.Model
        };
        foreach (ONode child in n.Children)
        {
            treeNode.Nodes.Add(ToTreeNode(child));
        }

        return treeNode;
    }

    private void AddNode(bool root)
    {
        OutlineModel outlineModel = _spec.NewModel();
        TreeNode treeNode = new TreeNode(outlineModel.Text)
        {
            Tag = outlineModel
        };
        TreeNode? selectedNode = _tree.SelectedNode;
        if (root || selectedNode == null || selectedNode.Level >= _spec.MaxDepth - 1)
        {
            _tree.Nodes.Add(treeNode);
        }
        else
        {
            selectedNode.Nodes.Add(treeNode);
            selectedNode.Expand();
        }

        _tree.SelectedNode = treeNode;
        treeNode.BeginEdit();
    }

    private void MoveNode(int delta)
    {
        TreeNode? selectedNode = _tree.SelectedNode;
        if (selectedNode != null)
        {
            TreeNodeCollection treeNodeCollection = selectedNode.Parent?.Nodes ?? _tree.Nodes;
            int num = treeNodeCollection.IndexOf(selectedNode);
            int num2 = num + delta;
            if (num2 >= 0 && num2 < treeNodeCollection.Count)
            {
                treeNodeCollection.Remove(selectedNode);
                treeNodeCollection.Insert(num2, selectedNode);
                _tree.SelectedNode = selectedNode;
            }
        }
    }

    private string Serialize()
    {
        return _spec.Serialize(FromTree(_tree.Nodes));
        static List<ONode> FromTree(TreeNodeCollection nodes)
        {
            List<ONode> list = new List<ONode>();
            foreach (TreeNode node in nodes)
            {
                OutlineModel model = (node.Tag as OutlineModel) ?? new TreeNodeModel
                {
                    Text = node.Text
                };
                ONode oNode = new ONode(model);
                oNode.Children.AddRange(FromTree(node.Nodes));
                list.Add(oNode);
            }

            return list;
        }
    }
}
