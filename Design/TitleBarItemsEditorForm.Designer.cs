#nullable disable

namespace XUI.Design;

partial class TitleBarItemsEditorForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _add = new XUI.Controls.XButton();
        _remove = new XUI.Controls.XButton();
        _up = new XUI.Controls.XButton();
        _down = new XUI.Controls.XButton();
        _list = new XUI.Editors.XItemList();
        _grid = new XUI.Editors.XPropertyGrid();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_add);
        _content.Controls.Add(_remove);
        _content.Controls.Add(_up);
        _content.Controls.Add(_down);
        _content.Controls.Add(_list);
        _content.Controls.Add(_grid);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _add
        // 
        _add.Glyph = "E710";
        _add.Location = new Point(14, 14);
        _add.Name = "_add";
        _add.Size = new Size(96, 34);
        _add.Style = XUI.Controls.ButtonStyle.Primary;
        _add.TabIndex = 0;
        _add.Text = "Add";
        _add.Click += AddButton_Click;
        // 
        // _remove
        // 
        _remove.Glyph = "E74D";
        _remove.Location = new Point(116, 14);
        _remove.Name = "_remove";
        _remove.Size = new Size(40, 34);
        _remove.TabIndex = 1;
        _remove.Click += RemoveButton_Click;
        // 
        // _up
        // 
        _up.Glyph = "E70E";
        _up.Location = new Point(162, 14);
        _up.Name = "_up";
        _up.Size = new Size(40, 34);
        _up.TabIndex = 2;
        _up.Click += UpButton_Click;
        // 
        // _down
        // 
        _down.Glyph = "E70D";
        _down.Location = new Point(208, 14);
        _down.Name = "_down";
        _down.Size = new Size(40, 34);
        _down.TabIndex = 3;
        _down.Click += DownButton_Click;
        // 
        // _list
        // 
        _list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        _list.Location = new Point(14, 56);
        _list.Name = "_list";
        _list.RowHeight = 30;
        _list.Size = new Size(280, 366);
        _list.TabIndex = 4;
        _list.SelectedIndexChanged += List_SelectedIndexChanged;
        // 
        // _grid
        // 
        _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _grid.Location = new Point(304, 14);
        _grid.Name = "_grid";
        _grid.Size = new Size(402, 408);
        _grid.TabIndex = 5;
        _grid.PropertyValueChanged += Grid_PropertyValueChanged;
        // 
        // _ok
        // 
        _ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(514, 432);
        _ok.Name = "_ok";
        _ok.Size = new Size(92, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 6;
        _ok.Text = "OK";
        // 
        // _cancel
        // 
        _cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(614, 432);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(92, 34);
        _cancel.TabIndex = 7;
        _cancel.Text = "Cancel";
        // 
        // TitleBarItemsEditorForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(722, 514);
        Controls.Add(_content);
        MinimizeBox = false;
        MinimumSize = new Size(620, 420);
        Name = "TitleBarItemsEditorForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Title bar items";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XButton _add;
    private XUI.Controls.XButton _remove;
    private XUI.Controls.XButton _up;
    private XUI.Controls.XButton _down;
    private XUI.Editors.XItemList _list;
    private XUI.Editors.XPropertyGrid _grid;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
