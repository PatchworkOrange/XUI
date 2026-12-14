#nullable disable

namespace XUI.Boards;

partial class KanbanCardEditorForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _title = new XUI.Controls.XTextBox();
        _description = new XUI.Controls.XTextBox();
        _columnLabel = new XUI.Controls.XLabel();
        _column = new XUI.Controls.XComboBox();
        _laneLabel = new XUI.Controls.XLabel();
        _lane = new XUI.Controls.XComboBox();
        _assigneeLabel = new XUI.Controls.XLabel();
        _assignee = new XUI.Controls.XComboBox();
        _dueLabel = new XUI.Controls.XLabel();
        _due = new XUI.Editors.XDatePicker();
        _priorityLabel = new XUI.Controls.XLabel();
        _priority = new XUI.Controls.XComboBox();
        _colorLabel = new XUI.Controls.XLabel();
        _color = new XUI.Controls.XComboBox();
        _checklistLabel = new XUI.Controls.XLabel();
        _done = new XUI.Editors.XNumericUpDown();
        _ofLabel = new XUI.Controls.XLabel();
        _total = new XUI.Editors.XNumericUpDown();
        _tagsLabel = new XUI.Controls.XLabel();
        _tags = new XUI.Editors.XTokenEdit();
        _error = new XUI.Controls.XLabel();
        _delete = new XUI.Controls.XButton();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_title);
        _content.Controls.Add(_description);
        _content.Controls.Add(_columnLabel);
        _content.Controls.Add(_column);
        _content.Controls.Add(_laneLabel);
        _content.Controls.Add(_lane);
        _content.Controls.Add(_assigneeLabel);
        _content.Controls.Add(_assignee);
        _content.Controls.Add(_dueLabel);
        _content.Controls.Add(_due);
        _content.Controls.Add(_priorityLabel);
        _content.Controls.Add(_priority);
        _content.Controls.Add(_colorLabel);
        _content.Controls.Add(_color);
        _content.Controls.Add(_checklistLabel);
        _content.Controls.Add(_done);
        _content.Controls.Add(_ofLabel);
        _content.Controls.Add(_total);
        _content.Controls.Add(_tagsLabel);
        _content.Controls.Add(_tags);
        _content.Controls.Add(_error);
        _content.Controls.Add(_delete);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _title
        // 
        _title.Location = new Point(20, 14);
        _title.Name = "_title";
        _title.PlaceholderText = "Title";
        _title.Size = new Size(520, 32);
        _title.TabIndex = 0;
        // 
        // _description
        // 
        _description.Location = new Point(20, 54);
        _description.Multiline = true;
        _description.Name = "_description";
        _description.PlaceholderText = "Description";
        _description.ScrollBars = ScrollBars.Vertical;
        _description.Size = new Size(520, 84);
        _description.TabIndex = 1;
        // 
        // _columnLabel
        // 
        _columnLabel.AutoSize = true;
        _columnLabel.Location = new Point(20, 153);
        _columnLabel.Name = "_columnLabel";
        _columnLabel.Style = XUI.Controls.LabelStyle.Muted;
        _columnLabel.Text = "Column";
        // 
        // _column
        // 
        _column.Location = new Point(120, 146);
        _column.Name = "_column";
        _column.Size = new Size(170, 32);
        _column.TabIndex = 2;
        // 
        // _laneLabel
        // 
        _laneLabel.AutoSize = true;
        _laneLabel.Location = new Point(306, 153);
        _laneLabel.Name = "_laneLabel";
        _laneLabel.Style = XUI.Controls.LabelStyle.Muted;
        _laneLabel.Text = "Lane";
        // 
        // _lane
        // 
        _lane.Location = new Point(360, 146);
        _lane.Name = "_lane";
        _lane.Size = new Size(180, 32);
        _lane.TabIndex = 3;
        // 
        // _assigneeLabel
        // 
        _assigneeLabel.AutoSize = true;
        _assigneeLabel.Location = new Point(20, 193);
        _assigneeLabel.Name = "_assigneeLabel";
        _assigneeLabel.Style = XUI.Controls.LabelStyle.Muted;
        _assigneeLabel.Text = "Assignee";
        // 
        // _assignee
        // 
        _assignee.DropDownStyle = ComboBoxStyle.DropDownList;
        _assignee.Location = new Point(120, 186);
        _assignee.Name = "_assignee";
        _assignee.Size = new Size(170, 32);
        _assignee.TabIndex = 4;
        // 
        // _dueLabel
        // 
        _dueLabel.AutoSize = true;
        _dueLabel.Location = new Point(306, 193);
        _dueLabel.Name = "_dueLabel";
        _dueLabel.Style = XUI.Controls.LabelStyle.Muted;
        _dueLabel.Text = "Due";
        // 
        // _due
        // 
        _due.AllowNull = true;
        _due.Location = new Point(360, 186);
        _due.Name = "_due";
        _due.Size = new Size(180, 32);
        _due.TabIndex = 5;
        // 
        // _priorityLabel
        // 
        _priorityLabel.AutoSize = true;
        _priorityLabel.Location = new Point(20, 233);
        _priorityLabel.Name = "_priorityLabel";
        _priorityLabel.Style = XUI.Controls.LabelStyle.Muted;
        _priorityLabel.Text = "Priority";
        // 
        // _priority
        // 
        _priority.Location = new Point(120, 226);
        _priority.Name = "_priority";
        _priority.Size = new Size(170, 32);
        _priority.TabIndex = 6;
        // 
        // _colorLabel
        // 
        _colorLabel.AutoSize = true;
        _colorLabel.Location = new Point(306, 233);
        _colorLabel.Name = "_colorLabel";
        _colorLabel.Style = XUI.Controls.LabelStyle.Muted;
        _colorLabel.Text = "Color";
        // 
        // _color
        // 
        _color.DrawMode = DrawMode.OwnerDrawFixed;
        _color.Location = new Point(360, 226);
        _color.Name = "_color";
        _color.Size = new Size(180, 32);
        _color.TabIndex = 7;
        _color.DrawItem += ColorComboBox_DrawItem;
        // 
        // _checklistLabel
        // 
        _checklistLabel.AutoSize = true;
        _checklistLabel.Location = new Point(20, 273);
        _checklistLabel.Name = "_checklistLabel";
        _checklistLabel.Style = XUI.Controls.LabelStyle.Muted;
        _checklistLabel.Text = "Checklist";
        // 
        // _done
        // 
        _done.Location = new Point(120, 266);
        _done.Maximum = 999;
        _done.Minimum = 0;
        _done.Name = "_done";
        _done.Size = new Size(80, 32);
        _done.TabIndex = 8;
        // 
        // _ofLabel
        // 
        _ofLabel.AutoSize = true;
        _ofLabel.Location = new Point(208, 273);
        _ofLabel.Name = "_ofLabel";
        _ofLabel.Style = XUI.Controls.LabelStyle.Muted;
        _ofLabel.Text = "of";
        // 
        // _total
        // 
        _total.Location = new Point(232, 266);
        _total.Maximum = 999;
        _total.Minimum = 0;
        _total.Name = "_total";
        _total.Size = new Size(80, 32);
        _total.TabIndex = 9;
        // 
        // _tagsLabel
        // 
        _tagsLabel.AutoSize = true;
        _tagsLabel.Location = new Point(20, 313);
        _tagsLabel.Name = "_tagsLabel";
        _tagsLabel.Style = XUI.Controls.LabelStyle.Muted;
        _tagsLabel.Text = "Tags";
        // 
        // _tags
        // 
        _tags.AutoHeight = false;
        _tags.Location = new Point(120, 306);
        _tags.Name = "_tags";
        _tags.PlaceholderText = "Add a tag and press Enter";
        _tags.Size = new Size(420, 36);
        _tags.TabIndex = 10;
        // 
        // _error
        // 
        _error.AutoSize = false;
        _error.Location = new Point(20, 350);
        _error.Name = "_error";
        _error.Size = new Size(520, 22);
        // 
        // _delete
        // 
        _delete.Location = new Point(20, 376);
        _delete.Name = "_delete";
        _delete.Size = new Size(96, 34);
        _delete.TabIndex = 13;
        _delete.Text = "Delete";
        _delete.Click += DeleteButton_Click;
        // 
        // _ok
        // 
        _ok.Location = new Point(340, 376);
        _ok.Name = "_ok";
        _ok.Size = new Size(96, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 11;
        _ok.Text = "OK";
        _ok.Click += OkButton_Click;
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(444, 376);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 12;
        _cancel.Text = "Cancel";
        // 
        // KanbanCardEditorForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(562, 460);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "KanbanCardEditorForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Card";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XTextBox _title;
    private XUI.Controls.XTextBox _description;
    private XUI.Controls.XLabel _columnLabel;
    private XUI.Controls.XComboBox _column;
    private XUI.Controls.XLabel _laneLabel;
    private XUI.Controls.XComboBox _lane;
    private XUI.Controls.XLabel _assigneeLabel;
    private XUI.Controls.XComboBox _assignee;
    private XUI.Controls.XLabel _dueLabel;
    private XUI.Editors.XDatePicker _due;
    private XUI.Controls.XLabel _priorityLabel;
    private XUI.Controls.XComboBox _priority;
    private XUI.Controls.XLabel _colorLabel;
    private XUI.Controls.XComboBox _color;
    private XUI.Controls.XLabel _checklistLabel;
    private XUI.Editors.XNumericUpDown _done;
    private XUI.Controls.XLabel _ofLabel;
    private XUI.Editors.XNumericUpDown _total;
    private XUI.Controls.XLabel _tagsLabel;
    private XUI.Editors.XTokenEdit _tags;
    private XUI.Controls.XLabel _error;
    private XUI.Controls.XButton _delete;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
