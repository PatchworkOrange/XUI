#nullable disable

namespace XUI.Scheduling;

partial class AppointmentEditorForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _subject = new XUI.Controls.XTextBox();
        _location = new XUI.Controls.XTextBox();
        _startLabel = new XUI.Controls.XLabel();
        _startDate = new XUI.Editors.XDatePicker();
        _startTime = new XUI.Editors.XTimePicker();
        _allDay = new XUI.Controls.XCheckBox();
        _endLabelCaption = new XUI.Controls.XLabel();
        _endDate = new XUI.Editors.XDatePicker();
        _endTime = new XUI.Editors.XTimePicker();
        _zoneLabel = new XUI.Controls.XLabel();
        _zone = new XUI.Controls.XComboBox();
        _labelCaption = new XUI.Controls.XLabel();
        _label = new XUI.Controls.XComboBox();
        _showAsLabel = new XUI.Controls.XLabel();
        _status = new XUI.Controls.XComboBox();
        _resourceLabel = new XUI.Controls.XLabel();
        _resource = new XUI.Controls.XComboBox();
        _reminderLabel = new XUI.Controls.XLabel();
        _reminder = new XUI.Controls.XComboBox();
        _repeatLabel = new XUI.Controls.XLabel();
        _repeat = new XUI.Controls.XComboBox();
        _recurPanel = new Panel();
        _everyLabel = new XUI.Controls.XLabel();
        _interval = new XUI.Editors.XNumericUpDown();
        _intervalUnit = new XUI.Controls.XLabel();
        _monthlyMode = new XUI.Controls.XComboBox();
        _day0 = new XUI.Controls.XCheckBox();
        _day1 = new XUI.Controls.XCheckBox();
        _day2 = new XUI.Controls.XCheckBox();
        _day3 = new XUI.Controls.XCheckBox();
        _day4 = new XUI.Controls.XCheckBox();
        _day5 = new XUI.Controls.XCheckBox();
        _day6 = new XUI.Controls.XCheckBox();
        _endLabel = new XUI.Controls.XLabel();
        _endMode = new XUI.Controls.XComboBox();
        _count = new XUI.Editors.XNumericUpDown();
        _until = new XUI.Editors.XDatePicker();
        _summary = new XUI.Controls.XLabel();
        _notes = new XUI.Controls.XTextBox();
        _error = new XUI.Controls.XLabel();
        _delete = new XUI.Controls.XButton();
        _save = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        _recurPanel.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_subject);
        _content.Controls.Add(_location);
        _content.Controls.Add(_startLabel);
        _content.Controls.Add(_startDate);
        _content.Controls.Add(_startTime);
        _content.Controls.Add(_allDay);
        _content.Controls.Add(_endLabelCaption);
        _content.Controls.Add(_endDate);
        _content.Controls.Add(_endTime);
        _content.Controls.Add(_zoneLabel);
        _content.Controls.Add(_zone);
        _content.Controls.Add(_labelCaption);
        _content.Controls.Add(_label);
        _content.Controls.Add(_showAsLabel);
        _content.Controls.Add(_status);
        _content.Controls.Add(_resourceLabel);
        _content.Controls.Add(_resource);
        _content.Controls.Add(_reminderLabel);
        _content.Controls.Add(_reminder);
        _content.Controls.Add(_repeatLabel);
        _content.Controls.Add(_repeat);
        _content.Controls.Add(_recurPanel);
        _content.Controls.Add(_notes);
        _content.Controls.Add(_error);
        _content.Controls.Add(_delete);
        _content.Controls.Add(_save);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _subject
        // 
        _subject.Location = new Point(20, 14);
        _subject.Name = "_subject";
        _subject.PlaceholderText = "Subject";
        _subject.Size = new Size(520, 32);
        _subject.TabIndex = 0;
        // 
        // _location
        // 
        _location.Location = new Point(20, 54);
        _location.Name = "_location";
        _location.PlaceholderText = "Location";
        _location.Size = new Size(520, 32);
        _location.TabIndex = 1;
        // 
        // _startLabel
        // 
        _startLabel.AutoSize = true;
        _startLabel.Location = new Point(20, 101);
        _startLabel.Name = "_startLabel";
        _startLabel.Style = XUI.Controls.LabelStyle.Muted;
        _startLabel.Text = "Start";
        // 
        // _startDate
        // 
        _startDate.Location = new Point(110, 94);
        _startDate.Name = "_startDate";
        _startDate.Size = new Size(170, 32);
        _startDate.TabIndex = 3;
        _startDate.ValueChanged += StartDate_ValueChanged;
        // 
        // _startTime
        // 
        _startTime.Location = new Point(288, 94);
        _startTime.MinuteIncrement = 15;
        _startTime.Name = "_startTime";
        _startTime.Size = new Size(130, 32);
        _startTime.TabIndex = 4;
        // 
        // _allDay
        // 
        _allDay.AutoSize = true;
        _allDay.Location = new Point(432, 101);
        _allDay.Name = "_allDay";
        _allDay.TabIndex = 5;
        _allDay.Text = "All day";
        _allDay.CheckedChanged += AllDay_CheckedChanged;
        // 
        // _endLabelCaption
        // 
        _endLabelCaption.AutoSize = true;
        _endLabelCaption.Location = new Point(20, 141);
        _endLabelCaption.Name = "_endLabelCaption";
        _endLabelCaption.Style = XUI.Controls.LabelStyle.Muted;
        _endLabelCaption.Text = "End";
        // 
        // _endDate
        // 
        _endDate.Location = new Point(110, 134);
        _endDate.Name = "_endDate";
        _endDate.Size = new Size(170, 32);
        _endDate.TabIndex = 7;
        // 
        // _endTime
        // 
        _endTime.Location = new Point(288, 134);
        _endTime.MinuteIncrement = 15;
        _endTime.Name = "_endTime";
        _endTime.Size = new Size(130, 32);
        _endTime.TabIndex = 8;
        // 
        // _zoneLabel
        // 
        _zoneLabel.AutoSize = true;
        _zoneLabel.Location = new Point(20, 181);
        _zoneLabel.Name = "_zoneLabel";
        _zoneLabel.Style = XUI.Controls.LabelStyle.Muted;
        _zoneLabel.Text = "Time zone";
        // 
        // _zone
        // 
        _zone.DropDownStyle = ComboBoxStyle.DropDownList;
        _zone.Location = new Point(110, 174);
        _zone.Name = "_zone";
        _zone.Size = new Size(430, 32);
        _zone.TabIndex = 10;
        // 
        // _labelCaption
        // 
        _labelCaption.AutoSize = true;
        _labelCaption.Location = new Point(20, 221);
        _labelCaption.Name = "_labelCaption";
        _labelCaption.Style = XUI.Controls.LabelStyle.Muted;
        _labelCaption.Text = "Label";
        // 
        // _label
        // 
        _label.DrawMode = DrawMode.OwnerDrawFixed;
        _label.DropDownStyle = ComboBoxStyle.DropDownList;
        _label.Location = new Point(110, 214);
        _label.Name = "_label";
        _label.Size = new Size(170, 32);
        _label.TabIndex = 12;
        _label.DrawItem += DrawLabelItem;
        // 
        // _showAsLabel
        // 
        _showAsLabel.AutoSize = true;
        _showAsLabel.Location = new Point(296, 221);
        _showAsLabel.Name = "_showAsLabel";
        _showAsLabel.Style = XUI.Controls.LabelStyle.Muted;
        _showAsLabel.Text = "Show as";
        // 
        // _status
        // 
        _status.DropDownStyle = ComboBoxStyle.DropDownList;
        _status.Location = new Point(366, 214);
        _status.Name = "_status";
        _status.Size = new Size(174, 32);
        _status.TabIndex = 14;
        // 
        // _resourceLabel
        // 
        _resourceLabel.AutoSize = true;
        _resourceLabel.Location = new Point(20, 261);
        _resourceLabel.Name = "_resourceLabel";
        _resourceLabel.Style = XUI.Controls.LabelStyle.Muted;
        _resourceLabel.Text = "Resource";
        // 
        // _resource
        // 
        _resource.DropDownStyle = ComboBoxStyle.DropDownList;
        _resource.Location = new Point(110, 254);
        _resource.Name = "_resource";
        _resource.Size = new Size(170, 32);
        _resource.TabIndex = 16;
        // 
        // _reminderLabel
        // 
        _reminderLabel.AutoSize = true;
        _reminderLabel.Location = new Point(296, 261);
        _reminderLabel.Name = "_reminderLabel";
        _reminderLabel.Style = XUI.Controls.LabelStyle.Muted;
        _reminderLabel.Text = "Reminder";
        // 
        // _reminder
        // 
        _reminder.DropDownStyle = ComboBoxStyle.DropDownList;
        _reminder.Location = new Point(366, 254);
        _reminder.Name = "_reminder";
        _reminder.Size = new Size(174, 32);
        _reminder.TabIndex = 18;
        // 
        // _repeatLabel
        // 
        _repeatLabel.AutoSize = true;
        _repeatLabel.Location = new Point(20, 301);
        _repeatLabel.Name = "_repeatLabel";
        _repeatLabel.Style = XUI.Controls.LabelStyle.Muted;
        _repeatLabel.Text = "Repeat";
        // 
        // _repeat
        // 
        _repeat.DropDownStyle = ComboBoxStyle.DropDownList;
        _repeat.Location = new Point(110, 294);
        _repeat.Name = "_repeat";
        _repeat.Size = new Size(170, 32);
        _repeat.TabIndex = 20;
        _repeat.SelectedIndexChanged += Repeat_SelectedIndexChanged;
        // 
        // _recurPanel
        // 
        _recurPanel.BackColor = Color.Transparent;
        _recurPanel.Controls.Add(_count);
        _recurPanel.Controls.Add(_day0);
        _recurPanel.Controls.Add(_day1);
        _recurPanel.Controls.Add(_day2);
        _recurPanel.Controls.Add(_day3);
        _recurPanel.Controls.Add(_day4);
        _recurPanel.Controls.Add(_day5);
        _recurPanel.Controls.Add(_day6);
        _recurPanel.Controls.Add(_endLabel);
        _recurPanel.Controls.Add(_endMode);
        _recurPanel.Controls.Add(_everyLabel);
        _recurPanel.Controls.Add(_interval);
        _recurPanel.Controls.Add(_intervalUnit);
        _recurPanel.Controls.Add(_monthlyMode);
        _recurPanel.Controls.Add(_summary);
        _recurPanel.Controls.Add(_until);
        _recurPanel.Location = new Point(20, 334);
        _recurPanel.Name = "_recurPanel";
        _recurPanel.Size = new Size(520, 142);
        _recurPanel.TabIndex = 21;
        // 
        // _everyLabel
        // 
        _everyLabel.AutoSize = true;
        _everyLabel.Location = new Point(0, 7);
        _everyLabel.Name = "_everyLabel";
        _everyLabel.Style = XUI.Controls.LabelStyle.Muted;
        _everyLabel.Text = "Every";
        // 
        // _interval
        // 
        _interval.Location = new Point(90, 0);
        _interval.Maximum = 99;
        _interval.Minimum = 1;
        _interval.Name = "_interval";
        _interval.Size = new Size(90, 32);
        _interval.TabIndex = 23;
        _interval.Value = 1;
        _interval.ValueChanged += Recurrence_Changed;
        // 
        // _intervalUnit
        // 
        _intervalUnit.AutoSize = true;
        _intervalUnit.Location = new Point(188, 7);
        _intervalUnit.Name = "_intervalUnit";
        _intervalUnit.Text = "week(s)";
        // 
        // _monthlyMode
        // 
        _monthlyMode.DropDownStyle = ComboBoxStyle.DropDownList;
        _monthlyMode.Location = new Point(260, 0);
        _monthlyMode.Name = "_monthlyMode";
        _monthlyMode.Size = new Size(260, 32);
        _monthlyMode.TabIndex = 25;
        _monthlyMode.SelectedIndexChanged += Recurrence_Changed;
        // 
        // _day0
        // 
        _day0.AutoSize = true;
        _day0.Location = new Point(90, 46);
        _day0.Name = "_day0";
        _day0.TabIndex = 26;
        _day0.Text = "Su";
        _day0.CheckedChanged += Recurrence_Changed;
        // 
        // _day1
        // 
        _day1.AutoSize = true;
        _day1.Location = new Point(152, 46);
        _day1.Name = "_day1";
        _day1.TabIndex = 27;
        _day1.Text = "Mo";
        _day1.CheckedChanged += Recurrence_Changed;
        // 
        // _day2
        // 
        _day2.AutoSize = true;
        _day2.Location = new Point(214, 46);
        _day2.Name = "_day2";
        _day2.TabIndex = 28;
        _day2.Text = "Tu";
        _day2.CheckedChanged += Recurrence_Changed;
        // 
        // _day3
        // 
        _day3.AutoSize = true;
        _day3.Location = new Point(276, 46);
        _day3.Name = "_day3";
        _day3.TabIndex = 29;
        _day3.Text = "We";
        _day3.CheckedChanged += Recurrence_Changed;
        // 
        // _day4
        // 
        _day4.AutoSize = true;
        _day4.Location = new Point(338, 46);
        _day4.Name = "_day4";
        _day4.TabIndex = 30;
        _day4.Text = "Th";
        _day4.CheckedChanged += Recurrence_Changed;
        // 
        // _day5
        // 
        _day5.AutoSize = true;
        _day5.Location = new Point(400, 46);
        _day5.Name = "_day5";
        _day5.TabIndex = 31;
        _day5.Text = "Fr";
        _day5.CheckedChanged += Recurrence_Changed;
        // 
        // _day6
        // 
        _day6.AutoSize = true;
        _day6.Location = new Point(462, 46);
        _day6.Name = "_day6";
        _day6.TabIndex = 32;
        _day6.Text = "Sa";
        _day6.CheckedChanged += Recurrence_Changed;
        // 
        // _endLabel
        // 
        _endLabel.AutoSize = true;
        _endLabel.Location = new Point(0, 87);
        _endLabel.Name = "_endLabel";
        _endLabel.Style = XUI.Controls.LabelStyle.Muted;
        _endLabel.Text = "Ends";
        // 
        // _endMode
        // 
        _endMode.DropDownStyle = ComboBoxStyle.DropDownList;
        _endMode.Location = new Point(90, 80);
        _endMode.Name = "_endMode";
        _endMode.Size = new Size(150, 32);
        _endMode.TabIndex = 34;
        _endMode.SelectedIndexChanged += EndMode_SelectedIndexChanged;
        // 
        // _count
        // 
        _count.Location = new Point(248, 80);
        _count.Maximum = 999;
        _count.Minimum = 1;
        _count.Name = "_count";
        _count.Size = new Size(100, 32);
        _count.TabIndex = 35;
        _count.Value = 10;
        _count.ValueChanged += Recurrence_Changed;
        // 
        // _until
        // 
        _until.Location = new Point(248, 80);
        _until.Name = "_until";
        _until.Size = new Size(170, 32);
        _until.TabIndex = 36;
        _until.ValueChanged += Recurrence_Changed;
        // 
        // _summary
        // 
        _summary.AutoSize = false;
        _summary.Location = new Point(90, 116);
        _summary.Name = "_summary";
        _summary.Size = new Size(430, 22);
        _summary.Style = XUI.Controls.LabelStyle.Muted;
        // 
        // _notes
        // 
        _notes.Location = new Point(20, 476);
        _notes.Multiline = true;
        _notes.Name = "_notes";
        _notes.PlaceholderText = "Notes";
        _notes.ScrollBars = ScrollBars.Vertical;
        _notes.Size = new Size(520, 70);
        _notes.TabIndex = 38;
        // 
        // _error
        // 
        _error.AutoSize = false;
        _error.Location = new Point(20, 550);
        _error.Name = "_error";
        _error.Size = new Size(520, 22);
        // 
        // _delete
        // 
        _delete.Location = new Point(20, 578);
        _delete.Name = "_delete";
        _delete.Size = new Size(96, 34);
        _delete.TabIndex = 40;
        _delete.Text = "Delete";
        _delete.Click += DeleteButton_Click;
        // 
        // _save
        // 
        _save.Location = new Point(340, 578);
        _save.Name = "_save";
        _save.Size = new Size(96, 34);
        _save.Style = XUI.Controls.ButtonStyle.Primary;
        _save.TabIndex = 41;
        _save.Text = "Save";
        _save.Click += SaveButton_Click;
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(444, 578);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 42;
        _cancel.Text = "Cancel";
        // 
        // AppointmentEditorForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(562, 662);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "AppointmentEditorForm";
        ShowInTaskbar = false;
        Shown += AppointmentEditorForm_Shown;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Appointment";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        _recurPanel.ResumeLayout(false);
        _recurPanel.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XTextBox _subject;
    private XUI.Controls.XTextBox _location;
    private XUI.Controls.XLabel _startLabel;
    private XUI.Editors.XDatePicker _startDate;
    private XUI.Editors.XTimePicker _startTime;
    private XUI.Controls.XCheckBox _allDay;
    private XUI.Controls.XLabel _endLabelCaption;
    private XUI.Editors.XDatePicker _endDate;
    private XUI.Editors.XTimePicker _endTime;
    private XUI.Controls.XLabel _zoneLabel;
    private XUI.Controls.XComboBox _zone;
    private XUI.Controls.XLabel _labelCaption;
    private XUI.Controls.XComboBox _label;
    private XUI.Controls.XLabel _showAsLabel;
    private XUI.Controls.XComboBox _status;
    private XUI.Controls.XLabel _resourceLabel;
    private XUI.Controls.XComboBox _resource;
    private XUI.Controls.XLabel _reminderLabel;
    private XUI.Controls.XComboBox _reminder;
    private XUI.Controls.XLabel _repeatLabel;
    private XUI.Controls.XComboBox _repeat;
    private Panel _recurPanel;
    private XUI.Controls.XLabel _everyLabel;
    private XUI.Editors.XNumericUpDown _interval;
    private XUI.Controls.XLabel _intervalUnit;
    private XUI.Controls.XComboBox _monthlyMode;
    private XUI.Controls.XCheckBox _day0;
    private XUI.Controls.XCheckBox _day1;
    private XUI.Controls.XCheckBox _day2;
    private XUI.Controls.XCheckBox _day3;
    private XUI.Controls.XCheckBox _day4;
    private XUI.Controls.XCheckBox _day5;
    private XUI.Controls.XCheckBox _day6;
    private XUI.Controls.XLabel _endLabel;
    private XUI.Controls.XComboBox _endMode;
    private XUI.Editors.XNumericUpDown _count;
    private XUI.Editors.XDatePicker _until;
    private XUI.Controls.XLabel _summary;
    private XUI.Controls.XTextBox _notes;
    private XUI.Controls.XLabel _error;
    private XUI.Controls.XButton _delete;
    private XUI.Controls.XButton _save;
    private XUI.Controls.XButton _cancel;
}
