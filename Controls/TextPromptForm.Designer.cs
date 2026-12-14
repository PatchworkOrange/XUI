#nullable disable

namespace XUI.Controls;

partial class TextPromptForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _prompt = new XUI.Controls.XLabel();
        _box = new XUI.Controls.XTextBox();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_prompt);
        _content.Controls.Add(_box);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _prompt
        // 
        _prompt.AutoSize = true;
        _prompt.Location = new Point(12, 14);
        _prompt.Name = "_prompt";
        _prompt.Text = "Prompt";
        // 
        // _box
        // 
        _box.Location = new Point(12, 44);
        _box.Name = "_box";
        _box.Size = new Size(396, 28);
        _box.TabIndex = 1;
        // 
        // _ok
        // 
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(252, 92);
        _ok.Name = "_ok";
        _ok.Size = new Size(75, 34);
        _ok.TabIndex = 2;
        _ok.Text = "OK";
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(333, 92);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(75, 34);
        _cancel.TabIndex = 3;
        _cancel.Text = "Cancel";
        // 
        // TextPromptForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(422, 174);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "TextPromptForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Prompt";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _prompt;
    private XUI.Controls.XTextBox _box;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
