#nullable disable

namespace XUI.Design;

partial class OutlineEditorDialog
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _split = new SplitContainer();
        _treePanel = new Panel();
        _tree = new TreeView();
        _toolbar = new FlowLayoutPanel();
        _addRoot = new Button();
        _addChild = new Button();
        _delete = new Button();
        _up = new Button();
        _down = new Button();
        _grid = new PropertyGrid();
        _propertiesLabel = new Label();
        _buttons = new FlowLayoutPanel();
        _ok = new Button();
        _cancel = new Button();
        ((System.ComponentModel.ISupportInitialize)_split).BeginInit();
        _split.Panel1.SuspendLayout();
        _split.Panel2.SuspendLayout();
        _split.SuspendLayout();
        _treePanel.SuspendLayout();
        _toolbar.SuspendLayout();
        _buttons.SuspendLayout();
        SuspendLayout();
        // 
        // _split
        // 
        _split.Dock = DockStyle.Fill;
        _split.Name = "_split";
        _split.Panel1.Controls.Add(_treePanel);
        _split.Panel1MinSize = 240;
        _split.Panel2.Controls.Add(_grid);
        _split.Panel2.Controls.Add(_propertiesLabel);
        _split.Panel2MinSize = 190;
        _split.Size = new Size(700, 424);
        _split.SplitterDistance = 350;
        _split.TabIndex = 0;
        // 
        // _treePanel
        // 
        _treePanel.Controls.Add(_tree);
        _treePanel.Controls.Add(_toolbar);
        _treePanel.Dock = DockStyle.Fill;
        _treePanel.Name = "_treePanel";
        _treePanel.TabIndex = 0;
        // 
        // _tree
        // 
        _tree.Dock = DockStyle.Fill;
        _tree.HideSelection = false;
        _tree.LabelEdit = true;
        _tree.Name = "_tree";
        _tree.ShowNodeToolTips = true;
        _tree.TabIndex = 1;
        _tree.AfterLabelEdit += Tree_AfterLabelEdit;
        _tree.AfterSelect += Tree_AfterSelect;
        // 
        // _toolbar
        // 
        _toolbar.Controls.Add(_addRoot);
        _toolbar.Controls.Add(_addChild);
        _toolbar.Controls.Add(_delete);
        _toolbar.Controls.Add(_up);
        _toolbar.Controls.Add(_down);
        _toolbar.Dock = DockStyle.Top;
        _toolbar.Name = "_toolbar";
        _toolbar.Size = new Size(350, 32);
        _toolbar.TabIndex = 0;
        _toolbar.WrapContents = false;
        // 
        // _addRoot
        // 
        _addRoot.AutoSize = true;
        _addRoot.Margin = new Padding(2);
        _addRoot.Name = "_addRoot";
        _addRoot.TabIndex = 0;
        _addRoot.Text = "Add Root";
        _addRoot.Click += AddRootButton_Click;
        // 
        // _addChild
        // 
        _addChild.AutoSize = true;
        _addChild.Margin = new Padding(2);
        _addChild.Name = "_addChild";
        _addChild.TabIndex = 1;
        _addChild.Text = "Add Child";
        _addChild.Click += AddChildButton_Click;
        // 
        // _delete
        // 
        _delete.AutoSize = true;
        _delete.Margin = new Padding(2);
        _delete.Name = "_delete";
        _delete.TabIndex = 2;
        _delete.Text = "Delete";
        _delete.Click += DeleteButton_Click;
        // 
        // _up
        // 
        _up.AutoSize = true;
        _up.Margin = new Padding(2);
        _up.Name = "_up";
        _up.TabIndex = 3;
        _up.Text = "Up";
        _up.Click += UpButton_Click;
        // 
        // _down
        // 
        _down.AutoSize = true;
        _down.Margin = new Padding(2);
        _down.Name = "_down";
        _down.TabIndex = 4;
        _down.Text = "Down";
        _down.Click += DownButton_Click;
        // 
        // _grid
        // 
        _grid.Dock = DockStyle.Fill;
        _grid.Name = "_grid";
        _grid.TabIndex = 1;
        _grid.ToolbarVisible = false;
        _grid.PropertyValueChanged += Grid_PropertyValueChanged;
        // 
        // _propertiesLabel
        // 
        _propertiesLabel.Dock = DockStyle.Top;
        _propertiesLabel.Name = "_propertiesLabel";
        _propertiesLabel.Padding = new Padding(2, 6, 2, 2);
        _propertiesLabel.Size = new Size(346, 24);
        _propertiesLabel.TabIndex = 0;
        _propertiesLabel.Text = "Properties";
        // 
        // _buttons
        // 
        _buttons.Controls.Add(_ok);
        _buttons.Controls.Add(_cancel);
        _buttons.Dock = DockStyle.Bottom;
        _buttons.FlowDirection = FlowDirection.RightToLeft;
        _buttons.Location = new Point(0, 424);
        _buttons.Name = "_buttons";
        _buttons.Padding = new Padding(8);
        _buttons.Size = new Size(700, 46);
        _buttons.TabIndex = 1;
        // 
        // _ok
        // 
        _ok.DialogResult = DialogResult.OK;
        _ok.Name = "_ok";
        _ok.Size = new Size(88, 23);
        _ok.TabIndex = 0;
        _ok.Text = "OK";
        _ok.Click += OkButton_Click;
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(88, 23);
        _cancel.TabIndex = 1;
        _cancel.Text = "Cancel";
        // 
        // OutlineEditorDialog
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(700, 470);
        Controls.Add(_split);
        Controls.Add(_buttons);
        FormBorderStyle = FormBorderStyle.SizableToolWindow;
        MaximizeBox = false;
        MinimizeBox = false;
        MinimumSize = new Size(540, 360);
        Name = "OutlineEditorDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Edit outline";
        _split.Panel1.ResumeLayout(false);
        _split.Panel2.ResumeLayout(false);
        ((System.ComponentModel.ISupportInitialize)_split).EndInit();
        _split.ResumeLayout(false);
        _treePanel.ResumeLayout(false);
        _treePanel.PerformLayout();
        _toolbar.ResumeLayout(false);
        _toolbar.PerformLayout();
        _buttons.ResumeLayout(false);
        ResumeLayout(false);
    }

    private SplitContainer _split;
    private Panel _treePanel;
    private TreeView _tree;
    private FlowLayoutPanel _toolbar;
    private Button _addRoot;
    private Button _addChild;
    private Button _delete;
    private Button _up;
    private Button _down;
    private PropertyGrid _grid;
    private Label _propertiesLabel;
    private FlowLayoutPanel _buttons;
    private Button _ok;
    private Button _cancel;
}
