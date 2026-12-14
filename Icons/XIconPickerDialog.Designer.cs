#nullable disable

namespace XUI.Icons;

partial class XIconPickerDialog
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _search = new XUI.Controls.XTextBox();
        _set = new XUI.Controls.XComboBox();
        _categories = new XUI.Editors.XItemList();
        _grid = new XGlyphGrid();
        _preview = new IconPreviewPane();
        _count = new XUI.Controls.XLabel();
        _value = new XUI.Controls.XTextBox();
        _none = new XUI.Controls.XButton();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_search);
        _content.Controls.Add(_set);
        _content.Controls.Add(_categories);
        _content.Controls.Add(_grid);
        _content.Controls.Add(_preview);
        _content.Controls.Add(_count);
        _content.Controls.Add(_value);
        _content.Controls.Add(_none);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _search
        // 
        _search.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _search.Location = new Point(14, 14);
        _search.Name = "_search";
        _search.PlaceholderText = "Search icons: scissors, arrow, save, mail…";
        _search.Size = new Size(644, 32);
        _search.TabIndex = 0;
        _search.TextChanged += Search_TextChanged;
        // 
        // _set
        // 
        _set.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _set.DropDownStyle = ComboBoxStyle.DropDownList;
        _set.Location = new Point(666, 14);
        _set.Name = "_set";
        _set.Size = new Size(180, 32);
        _set.TabIndex = 1;
        _set.SelectedIndexChanged += Set_SelectedIndexChanged;
        // 
        // _categories
        // 
        _categories.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
        _categories.Location = new Point(14, 56);
        _categories.Name = "_categories";
        _categories.RowHeight = 26;
        _categories.Size = new Size(170, 446);
        _categories.TabIndex = 2;
        _categories.SelectedIndexChanged += Categories_SelectedIndexChanged;
        // 
        // _grid
        // 
        _grid.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _grid.CellSize = 46;
        _grid.Location = new Point(192, 56);
        _grid.Name = "_grid";
        _grid.ShowNames = true;
        _grid.Size = new Size(446, 446);
        _grid.TabIndex = 3;
        _grid.CellActivated += Grid_CellActivated;
        _grid.SelectionChanged += Grid_SelectionChanged;
        // 
        // _preview
        // 
        _preview.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Right;
        _preview.Location = new Point(646, 56);
        _preview.Name = "_preview";
        _preview.Size = new Size(200, 446);
        _preview.TabIndex = 4;
        // 
        // _count
        // 
        _count.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _count.AutoSize = false;
        _count.Location = new Point(14, 512);
        _count.Name = "_count";
        _count.Size = new Size(170, 34);
        _count.Style = XUI.Controls.LabelStyle.Muted;
        _count.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _value
        // 
        _value.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
        _value.Location = new Point(192, 513);
        _value.Name = "_value";
        _value.Size = new Size(200, 32);
        _value.TabIndex = 6;
        _value.TextChanged += Value_TextChanged;
        // 
        // _none
        // 
        _none.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _none.Location = new Point(554, 512);
        _none.Name = "_none";
        _none.Size = new Size(92, 34);
        _none.TabIndex = 7;
        _none.Text = "No icon";
        _none.Click += NoneButton_Click;
        // 
        // _ok
        // 
        _ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(654, 512);
        _ok.Name = "_ok";
        _ok.Size = new Size(92, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 8;
        _ok.Text = "OK";
        _ok.Click += OkButton_Click;
        // 
        // _cancel
        // 
        _cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(754, 512);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(92, 34);
        _cancel.TabIndex = 9;
        _cancel.Text = "Cancel";
        // 
        // XIconPickerDialog
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(862, 594);
        Controls.Add(_content);
        KeyPreview = true;
        MinimizeBox = false;
        MinimumSize = new Size(640, 460);
        Name = "XIconPickerDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Choose an icon";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XTextBox _search;
    private XUI.Controls.XComboBox _set;
    private XUI.Editors.XItemList _categories;
    private XGlyphGrid _grid;
    private IconPreviewPane _preview;
    private XUI.Controls.XLabel _count;
    private XUI.Controls.XTextBox _value;
    private XUI.Controls.XButton _none;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
