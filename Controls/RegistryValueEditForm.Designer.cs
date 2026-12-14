#nullable disable

namespace XUI.Controls;

partial class RegistryValueEditForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _kindBox = new XUI.Controls.XComboBox();
        _dataBox = new XUI.Controls.XTextBox();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_kindBox);
        _content.Controls.Add(_dataBox);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _kindBox
        // 
        _kindBox.DropDownStyle = ComboBoxStyle.DropDownList;
        _kindBox.Location = new Point(12, 12);
        _kindBox.Name = "_kindBox";
        _kindBox.Size = new Size(180, 34);
        _kindBox.TabIndex = 0;
        // 
        // _dataBox
        // 
        _dataBox.Location = new Point(12, 48);
        _dataBox.Multiline = true;
        _dataBox.Name = "_dataBox";
        _dataBox.ScrollBars = ScrollBars.Both;
        _dataBox.Size = new Size(396, 120);
        _dataBox.TabIndex = 1;
        // 
        // _ok
        // 
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(252, 182);
        _ok.Name = "_ok";
        _ok.Size = new Size(75, 34);
        _ok.TabIndex = 2;
        _ok.Text = "OK";
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(333, 182);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(75, 34);
        _cancel.TabIndex = 3;
        _cancel.Text = "Cancel";
        // 
        // RegistryValueEditForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(422, 264);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "RegistryValueEditForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Edit value";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XComboBox _kindBox;
    private XUI.Controls.XTextBox _dataBox;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
