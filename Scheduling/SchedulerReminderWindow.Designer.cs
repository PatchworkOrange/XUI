#nullable disable

namespace XUI.Scheduling;

partial class SchedulerReminderWindow
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _header = new XUI.Controls.XLabel();
        _list = new XUI.Editors.XItemList();
        _open = new XUI.Controls.XButton();
        _dismiss = new XUI.Controls.XButton();
        _dismissAll = new XUI.Controls.XButton();
        _snooze = new XUI.Controls.XComboBox();
        _snoozeBtn = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_header);
        _content.Controls.Add(_list);
        _content.Controls.Add(_open);
        _content.Controls.Add(_dismiss);
        _content.Controls.Add(_dismissAll);
        _content.Controls.Add(_snooze);
        _content.Controls.Add(_snoozeBtn);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _header
        // 
        _header.AutoSize = false;
        _header.Location = new Point(14, 14);
        _header.Name = "_header";
        _header.Size = new Size(432, 26);
        _header.TextAlign = ContentAlignment.MiddleLeft;
        // 
        // _list
        // 
        _list.Location = new Point(14, 44);
        _list.Name = "_list";
        _list.RowHeight = 46;
        _list.Size = new Size(432, 180);
        _list.TabIndex = 1;
        _list.ItemClick += List_Changed;
        _list.SelectedIndexChanged += List_Changed;
        // 
        // _open
        // 
        _open.Glyph = "E8A7";
        _open.Location = new Point(14, 234);
        _open.Name = "_open";
        _open.Size = new Size(120, 32);
        _open.TabIndex = 2;
        _open.Text = "Open item";
        _open.Click += OpenButton_Click;
        // 
        // _dismiss
        // 
        _dismiss.Glyph = "E711";
        _dismiss.Location = new Point(218, 234);
        _dismiss.Name = "_dismiss";
        _dismiss.Size = new Size(110, 32);
        _dismiss.TabIndex = 3;
        _dismiss.Text = "Dismiss";
        _dismiss.Click += DismissButton_Click;
        // 
        // _dismissAll
        // 
        _dismissAll.Location = new Point(336, 234);
        _dismissAll.Name = "_dismissAll";
        _dismissAll.Size = new Size(110, 32);
        _dismissAll.TabIndex = 4;
        _dismissAll.Text = "Dismiss all";
        _dismissAll.Click += DismissAllButton_Click;
        // 
        // _snooze
        // 
        _snooze.DropDownStyle = ComboBoxStyle.DropDownList;
        _snooze.Location = new Point(14, 276);
        _snooze.Name = "_snooze";
        _snooze.Size = new Size(312, 32);
        _snooze.TabIndex = 5;
        // 
        // _snoozeBtn
        // 
        _snoozeBtn.Glyph = "E708";
        _snoozeBtn.Location = new Point(336, 276);
        _snoozeBtn.Name = "_snoozeBtn";
        _snoozeBtn.Size = new Size(110, 32);
        _snoozeBtn.Style = XUI.Controls.ButtonStyle.Primary;
        _snoozeBtn.TabIndex = 6;
        _snoozeBtn.Text = "Snooze";
        _snoozeBtn.Click += SnoozeButton_Click;
        // 
        // SchedulerReminderWindow
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(462, 364);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "SchedulerReminderWindow";
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Reminders";
        TopMost = true;
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _header;
    private XUI.Editors.XItemList _list;
    private XUI.Controls.XButton _open;
    private XUI.Controls.XButton _dismiss;
    private XUI.Controls.XButton _dismissAll;
    private XUI.Controls.XComboBox _snooze;
    private XUI.Controls.XButton _snoozeBtn;
}
