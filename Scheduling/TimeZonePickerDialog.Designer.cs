#nullable disable

namespace XUI.Scheduling;

partial class TimeZonePickerDialog
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _search = new XUI.Controls.XTextBox();
        _list = new XUI.Navigation.XListView();
        _hint = new XUI.Controls.XLabel();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_search);
        _content.Controls.Add(_list);
        _content.Controls.Add(_hint);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _search
        // 
        _search.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _search.Location = new Point(16, 12);
        _search.Name = "_search";
        _search.PlaceholderText = "Search: Tokyo, Pacific, UTC+5…";
        _search.Size = new Size(588, 32);
        _search.TabIndex = 0;
        _search.TextChanged += Search_TextChanged;
        // 
        // _list
        // 
        _list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _list.Location = new Point(16, 54);
        _list.Name = "_list";
        _list.RowHeight = 28;
        _list.Size = new Size(588, 406);
        _list.TabIndex = 1;
        _list.View = XUI.Navigation.ListViewMode.Details;
        _list.ItemActivate += List_ItemActivate;
        _list.ItemChecked += List_ItemChecked;
        _list.SelectedIndexChanged += List_SelectedIndexChanged;
        // 
        // _hint
        // 
        _hint.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
        _hint.AutoSize = false;
        _hint.Location = new Point(16, 470);
        _hint.Name = "_hint";
        _hint.Size = new Size(372, 34);
        _hint.Style = XUI.Controls.LabelStyle.Muted;
        _hint.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _ok
        // 
        _ok.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(404, 470);
        _ok.Name = "_ok";
        _ok.Size = new Size(96, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 3;
        _ok.Text = "OK";
        // 
        // _cancel
        // 
        _cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(508, 470);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 4;
        _cancel.Text = "Cancel";
        // 
        // TimeZonePickerDialog
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(622, 554);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.Sizable;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "TimeZonePickerDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Time zone";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XTextBox _search;
    private XUI.Navigation.XListView _list;
    private XUI.Controls.XLabel _hint;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
