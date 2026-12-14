#nullable disable

namespace XUI.Controls;

partial class HostsEntryDialog
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _ipLabel = new XUI.Controls.XLabel();
        _hostsLabel = new XUI.Controls.XLabel();
        _commentLabel = new XUI.Controls.XLabel();
        _enabledLabel = new XUI.Controls.XLabel();
        _ipBox = new XUI.Controls.XTextBox();
        _hostsBox = new XUI.Controls.XTextBox();
        _commentBox = new XUI.Controls.XTextBox();
        _enabledBox = new XUI.Controls.XComboBox();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_ipLabel);
        _content.Controls.Add(_hostsLabel);
        _content.Controls.Add(_commentLabel);
        _content.Controls.Add(_enabledLabel);
        _content.Controls.Add(_ipBox);
        _content.Controls.Add(_hostsBox);
        _content.Controls.Add(_commentBox);
        _content.Controls.Add(_enabledBox);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _ipLabel
        // 
        _ipLabel.AutoSize = true;
        _ipLabel.Location = new Point(12, 16);
        _ipLabel.Name = "_ipLabel";
        _ipLabel.Text = "IP address:";
        // 
        // _hostsLabel
        // 
        _hostsLabel.AutoSize = true;
        _hostsLabel.Location = new Point(12, 52);
        _hostsLabel.Name = "_hostsLabel";
        _hostsLabel.Text = "Hostnames:";
        // 
        // _commentLabel
        // 
        _commentLabel.AutoSize = true;
        _commentLabel.Location = new Point(12, 88);
        _commentLabel.Name = "_commentLabel";
        _commentLabel.Text = "Comment:";
        // 
        // _enabledLabel
        // 
        _enabledLabel.AutoSize = true;
        _enabledLabel.Location = new Point(12, 124);
        _enabledLabel.Name = "_enabledLabel";
        _enabledLabel.Text = "State:";
        // 
        // _ipBox
        // 
        _ipBox.Location = new Point(112, 12);
        _ipBox.Name = "_ipBox";
        _ipBox.Size = new Size(296, 28);
        _ipBox.TabIndex = 4;
        // 
        // _hostsBox
        // 
        _hostsBox.Location = new Point(112, 48);
        _hostsBox.Name = "_hostsBox";
        _hostsBox.PlaceholderText = "host1 host2 (spaces or commas)";
        _hostsBox.Size = new Size(296, 28);
        _hostsBox.TabIndex = 5;
        // 
        // _commentBox
        // 
        _commentBox.Location = new Point(112, 84);
        _commentBox.Name = "_commentBox";
        _commentBox.Size = new Size(296, 28);
        _commentBox.TabIndex = 6;
        // 
        // _enabledBox
        // 
        _enabledBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _enabledBox.Location = new Point(112, 120);
        _enabledBox.Name = "_enabledBox";
        _enabledBox.Size = new Size(140, 28);
        _enabledBox.TabIndex = 7;
        // 
        // _ok
        // 
        _ok.Location = new Point(252, 156);
        _ok.Name = "_ok";
        _ok.Size = new Size(75, 34);
        _ok.TabIndex = 8;
        _ok.Text = "OK";
        _ok.Click += OkButton_Click;
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(333, 156);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(75, 34);
        _cancel.TabIndex = 9;
        _cancel.Text = "Cancel";
        // 
        // HostsEntryDialog
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(422, 234);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "HostsEntryDialog";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Hosts entry";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _ipLabel;
    private XUI.Controls.XLabel _hostsLabel;
    private XUI.Controls.XLabel _commentLabel;
    private XUI.Controls.XLabel _enabledLabel;
    private XUI.Controls.XTextBox _ipBox;
    private XUI.Controls.XTextBox _hostsBox;
    private XUI.Controls.XTextBox _commentBox;
    private XUI.Controls.XComboBox _enabledBox;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
