#nullable disable

namespace XUI.Controls;

partial class TextInfoForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _box = new XUI.Controls.XTextBox();
        _ok = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_box);
        _content.Controls.Add(_ok);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _box
        // 
        _box.Dock = DockStyle.Fill;
        _box.Font = new Font("Consolas", 9.75F);
        _box.Multiline = true;
        _box.Name = "_box";
        _box.ReadOnly = true;
        _box.ScrollBars = ScrollBars.Both;
        _box.TabIndex = 0;
        // 
        // _ok
        // 
        _ok.DialogResult = DialogResult.OK;
        _ok.Dock = DockStyle.Bottom;
        _ok.Name = "_ok";
        _ok.Size = new Size(460, 32);
        _ok.TabIndex = 1;
        _ok.Text = "OK";
        // 
        // TextInfoForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(462, 334);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "TextInfoForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Information";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XTextBox _box;
    private XUI.Controls.XButton _ok;
}
