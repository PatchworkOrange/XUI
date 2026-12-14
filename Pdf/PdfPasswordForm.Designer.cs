#nullable disable

namespace XUI.Pdf;

partial class PdfPasswordForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _message = new XUI.Controls.XLabel();
        _box = new XUI.Controls.XTextBox();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_message);
        _content.Controls.Add(_box);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _message
        // 
        _message.AutoSize = false;
        _message.Location = new Point(16, 16);
        _message.Name = "_message";
        _message.Size = new Size(348, 40);
        _message.Text = "Enter the password for this document.";
        // 
        // _box
        // 
        _box.Location = new Point(16, 58);
        _box.Name = "_box";
        _box.Size = new Size(348, 34);
        _box.TabIndex = 1;
        _box.UseSystemPasswordChar = true;
        // 
        // _ok
        // 
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(188, 104);
        _ok.Name = "_ok";
        _ok.Size = new Size(84, 32);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 2;
        _ok.Text = "Open";
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(280, 104);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(84, 32);
        _cancel.TabIndex = 3;
        _cancel.Text = "Cancel";
        // 
        // PdfPasswordForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(382, 184);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "PdfPasswordForm";
        ShowInTaskbar = false;
        Shown += PdfPasswordForm_Shown;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Password";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _message;
    private XUI.Controls.XTextBox _box;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
