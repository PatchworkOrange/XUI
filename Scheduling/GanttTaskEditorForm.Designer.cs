#nullable disable

namespace XUI.Scheduling;

partial class GanttTaskEditorForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _name = new XUI.Controls.XTextBox();
        _startLabel = new XUI.Controls.XLabel();
        _start = new XUI.Editors.XDatePicker();
        _durationLabel = new XUI.Controls.XLabel();
        _duration = new XUI.Editors.XNumericUpDown();
        _progressLabel = new XUI.Controls.XLabel();
        _progress = new XUI.Editors.XNumericUpDown();
        _finish = new XUI.Controls.XLabel();
        _colorLabel = new XUI.Controls.XLabel();
        _color = new XUI.Controls.XComboBox();
        _manual = new XUI.Controls.XCheckBox();
        _calendarLabel = new XUI.Controls.XLabel();
        _calendar = new XUI.Controls.XComboBox();
        _effort = new XUI.Controls.XCheckBox();
        _predecessorsLabel = new XUI.Controls.XLabel();
        _addLink = new XUI.Controls.XButton();
        _links = new Panel();
        _resourcesLabel = new XUI.Controls.XLabel();
        _resources = new XUI.Editors.XTokenEdit();
        _notes = new XUI.Controls.XTextBox();
        _error = new XUI.Controls.XLabel();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_name);
        _content.Controls.Add(_startLabel);
        _content.Controls.Add(_start);
        _content.Controls.Add(_durationLabel);
        _content.Controls.Add(_duration);
        _content.Controls.Add(_progressLabel);
        _content.Controls.Add(_progress);
        _content.Controls.Add(_finish);
        _content.Controls.Add(_colorLabel);
        _content.Controls.Add(_color);
        _content.Controls.Add(_manual);
        _content.Controls.Add(_calendarLabel);
        _content.Controls.Add(_calendar);
        _content.Controls.Add(_effort);
        _content.Controls.Add(_predecessorsLabel);
        _content.Controls.Add(_addLink);
        _content.Controls.Add(_links);
        _content.Controls.Add(_resourcesLabel);
        _content.Controls.Add(_resources);
        _content.Controls.Add(_notes);
        _content.Controls.Add(_error);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _name
        // 
        _name.Location = new Point(20, 14);
        _name.Name = "_name";
        _name.PlaceholderText = "Task name";
        _name.Size = new Size(560, 32);
        _name.TabIndex = 0;
        // 
        // _startLabel
        // 
        _startLabel.AutoSize = true;
        _startLabel.Location = new Point(20, 61);
        _startLabel.Name = "_startLabel";
        _startLabel.Style = XUI.Controls.LabelStyle.Muted;
        _startLabel.Text = "Start";
        // 
        // _start
        // 
        _start.Location = new Point(120, 54);
        _start.Name = "_start";
        _start.Size = new Size(170, 32);
        _start.TabIndex = 2;
        _start.ValueChanged += Schedule_Changed;
        // 
        // _durationLabel
        // 
        _durationLabel.AutoSize = true;
        _durationLabel.Location = new Point(306, 61);
        _durationLabel.Name = "_durationLabel";
        _durationLabel.Style = XUI.Controls.LabelStyle.Muted;
        _durationLabel.Text = "Duration";
        // 
        // _duration
        // 
        _duration.Location = new Point(376, 54);
        _duration.Maximum = 9999;
        _duration.Minimum = 0;
        _duration.Name = "_duration";
        _duration.Size = new Size(100, 32);
        _duration.Suffix = " d";
        _duration.TabIndex = 4;
        _duration.ValueChanged += Schedule_Changed;
        // 
        // _progressLabel
        // 
        _progressLabel.AutoSize = true;
        _progressLabel.Location = new Point(20, 101);
        _progressLabel.Name = "_progressLabel";
        _progressLabel.Style = XUI.Controls.LabelStyle.Muted;
        _progressLabel.Text = "% complete";
        // 
        // _progress
        // 
        _progress.Increment = 5;
        _progress.Location = new Point(120, 94);
        _progress.Maximum = 100;
        _progress.Minimum = 0;
        _progress.Name = "_progress";
        _progress.Size = new Size(110, 32);
        _progress.Suffix = " %";
        _progress.TabIndex = 6;
        // 
        // _finish
        // 
        _finish.AutoSize = false;
        _finish.Location = new Point(306, 101);
        _finish.Name = "_finish";
        _finish.Size = new Size(274, 22);
        _finish.Style = XUI.Controls.LabelStyle.Muted;
        // 
        // _colorLabel
        // 
        _colorLabel.AutoSize = true;
        _colorLabel.Location = new Point(20, 141);
        _colorLabel.Name = "_colorLabel";
        _colorLabel.Style = XUI.Controls.LabelStyle.Muted;
        _colorLabel.Text = "Bar color";
        // 
        // _color
        // 
        _color.DrawMode = DrawMode.OwnerDrawFixed;
        _color.DropDownStyle = ComboBoxStyle.DropDownList;
        _color.Location = new Point(120, 134);
        _color.Name = "_color";
        _color.Size = new Size(170, 32);
        _color.TabIndex = 9;
        _color.DrawItem += ColorComboBox_DrawItem;
        // 
        // _manual
        // 
        _manual.AutoSize = true;
        _manual.Location = new Point(306, 140);
        _manual.Name = "_manual";
        _manual.TabIndex = 10;
        _manual.Text = "Manually scheduled";
        // 
        // _calendarLabel
        // 
        _calendarLabel.AutoSize = true;
        _calendarLabel.Location = new Point(20, 181);
        _calendarLabel.Name = "_calendarLabel";
        _calendarLabel.Style = XUI.Controls.LabelStyle.Muted;
        _calendarLabel.Text = "Calendar";
        // 
        // _calendar
        // 
        _calendar.DropDownStyle = ComboBoxStyle.DropDownList;
        _calendar.Location = new Point(120, 174);
        _calendar.Name = "_calendar";
        _calendar.Size = new Size(170, 32);
        _calendar.TabIndex = 12;
        _calendar.SelectedIndexChanged += Schedule_Changed;
        // 
        // _effort
        // 
        _effort.AutoSize = true;
        _effort.Location = new Point(306, 180);
        _effort.Name = "_effort";
        _effort.TabIndex = 13;
        _effort.Text = "Effort driven (keep the work when resources change)";
        // 
        // _predecessorsLabel
        // 
        _predecessorsLabel.AutoSize = true;
        _predecessorsLabel.Location = new Point(20, 222);
        _predecessorsLabel.Name = "_predecessorsLabel";
        _predecessorsLabel.Text = "Predecessors";
        // 
        // _addLink
        // 
        _addLink.Location = new Point(430, 216);
        _addLink.Name = "_addLink";
        _addLink.Size = new Size(150, 30);
        _addLink.Style = XUI.Controls.ButtonStyle.Subtle;
        _addLink.TabIndex = 15;
        _addLink.Text = "Add predecessor";
        _addLink.Click += AddLinkButton_Click;
        // 
        // _links
        // 
        _links.AutoScroll = true;
        _links.BackColor = Color.Transparent;
        _links.Location = new Point(20, 250);
        _links.Name = "_links";
        _links.Size = new Size(560, 150);
        _links.TabIndex = 16;
        // 
        // _resourcesLabel
        // 
        _resourcesLabel.AutoSize = true;
        _resourcesLabel.Location = new Point(20, 415);
        _resourcesLabel.Name = "_resourcesLabel";
        _resourcesLabel.Style = XUI.Controls.LabelStyle.Muted;
        _resourcesLabel.Text = "Resources";
        // 
        // _resources
        // 
        _resources.AutoHeight = false;
        _resources.Location = new Point(120, 408);
        _resources.Name = "_resources";
        _resources.PlaceholderText = "Type a name and press Enter";
        _resources.Size = new Size(460, 36);
        _resources.TabIndex = 18;
        // 
        // _notes
        // 
        _notes.Location = new Point(20, 452);
        _notes.Multiline = true;
        _notes.Name = "_notes";
        _notes.PlaceholderText = "Notes";
        _notes.ScrollBars = ScrollBars.Vertical;
        _notes.Size = new Size(560, 70);
        _notes.TabIndex = 19;
        // 
        // _error
        // 
        _error.AutoSize = false;
        _error.Location = new Point(20, 530);
        _error.Name = "_error";
        _error.Size = new Size(560, 22);
        // 
        // _ok
        // 
        _ok.Location = new Point(380, 556);
        _ok.Name = "_ok";
        _ok.Size = new Size(96, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 21;
        _ok.Text = "OK";
        _ok.Click += OkButton_Click;
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(484, 556);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 22;
        _cancel.Text = "Cancel";
        // 
        // GanttTaskEditorForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(602, 640);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "GanttTaskEditorForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Task";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XTextBox _name;
    private XUI.Controls.XLabel _startLabel;
    private XUI.Editors.XDatePicker _start;
    private XUI.Controls.XLabel _durationLabel;
    private XUI.Editors.XNumericUpDown _duration;
    private XUI.Controls.XLabel _progressLabel;
    private XUI.Editors.XNumericUpDown _progress;
    private XUI.Controls.XLabel _finish;
    private XUI.Controls.XLabel _colorLabel;
    private XUI.Controls.XComboBox _color;
    private XUI.Controls.XCheckBox _manual;
    private XUI.Controls.XLabel _calendarLabel;
    private XUI.Controls.XComboBox _calendar;
    private XUI.Controls.XCheckBox _effort;
    private XUI.Controls.XLabel _predecessorsLabel;
    private XUI.Controls.XButton _addLink;
    private Panel _links;
    private XUI.Controls.XLabel _resourcesLabel;
    private XUI.Editors.XTokenEdit _resources;
    private XUI.Controls.XTextBox _notes;
    private XUI.Controls.XLabel _error;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
