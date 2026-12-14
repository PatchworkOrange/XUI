#nullable disable

namespace XUI.Ribbon;

partial class RibbonCustomizeForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _tabsLabel = new XUI.Controls.XLabel();
        _commandsLabel = new XUI.Controls.XLabel();
        _tabs = new CheckOutline();
        _up = new XUI.Controls.XButton();
        _down = new XUI.Controls.XButton();
        _rename = new XUI.Controls.XButton();
        _filter = new XUI.Controls.XTextBox();
        _commands = new CheckOutline();
        _reset = new XUI.Controls.XButton();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_tabsLabel);
        _content.Controls.Add(_commandsLabel);
        _content.Controls.Add(_tabs);
        _content.Controls.Add(_up);
        _content.Controls.Add(_down);
        _content.Controls.Add(_rename);
        _content.Controls.Add(_filter);
        _content.Controls.Add(_commands);
        _content.Controls.Add(_reset);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _tabsLabel
        // 
        _tabsLabel.AutoSize = true;
        _tabsLabel.Location = new Point(16, 16);
        _tabsLabel.Name = "_tabsLabel";
        _tabsLabel.Style = XUI.Controls.LabelStyle.Muted;
        _tabsLabel.Text = "Tabs and groups";
        // 
        // _commandsLabel
        // 
        _commandsLabel.AutoSize = true;
        _commandsLabel.Location = new Point(458, 16);
        _commandsLabel.Name = "_commandsLabel";
        _commandsLabel.Style = XUI.Controls.LabelStyle.Muted;
        _commandsLabel.Text = "Quick Access Toolbar commands";
        // 
        // _tabs
        // 
        _tabs.Location = new Point(16, 40);
        _tabs.Name = "_tabs";
        _tabs.Size = new Size(300, 380);
        _tabs.TabIndex = 2;
        _tabs.CheckChanged += Tabs_CheckChanged;
        _tabs.RowDoubleClick += Tabs_RowDoubleClick;
        _tabs.SelectionChanged += Tabs_SelectionChanged;
        // 
        // _up
        // 
        _up.Location = new Point(332, 40);
        _up.Name = "_up";
        _up.Size = new Size(110, 32);
        _up.TabIndex = 3;
        _up.Text = "Move up";
        _up.Click += UpButton_Click;
        // 
        // _down
        // 
        _down.Location = new Point(332, 80);
        _down.Name = "_down";
        _down.Size = new Size(110, 32);
        _down.TabIndex = 4;
        _down.Text = "Move down";
        _down.Click += DownButton_Click;
        // 
        // _rename
        // 
        _rename.Location = new Point(332, 120);
        _rename.Name = "_rename";
        _rename.Size = new Size(110, 32);
        _rename.TabIndex = 5;
        _rename.Text = "Rename…";
        _rename.Click += RenameButton_Click;
        // 
        // _filter
        // 
        _filter.Location = new Point(458, 40);
        _filter.Name = "_filter";
        _filter.PlaceholderText = "Find a command";
        _filter.ShowClearButton = true;
        _filter.Size = new Size(300, 32);
        _filter.TabIndex = 6;
        _filter.TextChanged += Filter_TextChanged;
        // 
        // _commands
        // 
        _commands.Location = new Point(458, 80);
        _commands.Name = "_commands";
        _commands.Size = new Size(300, 340);
        _commands.TabIndex = 7;
        _commands.CheckChanged += Commands_CheckChanged;
        // 
        // _reset
        // 
        _reset.Location = new Point(16, 436);
        _reset.Name = "_reset";
        _reset.Size = new Size(96, 34);
        _reset.TabIndex = 8;
        _reset.Text = "Reset";
        _reset.Click += ResetButton_Click;
        // 
        // _ok
        // 
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(558, 436);
        _ok.Name = "_ok";
        _ok.Size = new Size(96, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 9;
        _ok.Text = "OK";
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(662, 436);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 10;
        _cancel.Text = "Cancel";
        // 
        // RibbonCustomizeForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(776, 520);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        FormClosed += RibbonCustomizeForm_FormClosed;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "RibbonCustomizeForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Customize the ribbon";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _tabsLabel;
    private XUI.Controls.XLabel _commandsLabel;
    private CheckOutline _tabs;
    private XUI.Controls.XButton _up;
    private XUI.Controls.XButton _down;
    private XUI.Controls.XButton _rename;
    private XUI.Controls.XTextBox _filter;
    private CheckOutline _commands;
    private XUI.Controls.XButton _reset;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
