#nullable disable

namespace XUI.Forms;

partial class XMessageBoxForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _message = new XUI.Controls.XLabel();
        _bar = new Panel();
        _button1 = new XUI.Controls.XButton();
        _button2 = new XUI.Controls.XButton();
        _button3 = new XUI.Controls.XButton();
        _bar.SuspendLayout();
        SuspendLayout();
        // 
        // _message
        // 
        _message.AutoSize = false;
        _message.Location = new Point(20, 52);
        _message.Name = "_message";
        _message.Size = new Size(296, 32);
        _message.Text = "Message";
        // 
        // _bar
        // 
        _bar.Controls.Add(_button1);
        _bar.Controls.Add(_button2);
        _bar.Controls.Add(_button3);
        _bar.Dock = DockStyle.Bottom;
        _bar.Location = new Point(0, 108);
        _bar.Name = "_bar";
        _bar.Size = new Size(336, 60);
        _bar.TabIndex = 0;
        // 
        // _button1
        // 
        _button1.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _button1.Location = new Point(16, 14);
        _button1.Name = "_button1";
        _button1.Size = new Size(96, 32);
        _button1.Style = XUI.Controls.ButtonStyle.Primary;
        _button1.TabIndex = 0;
        _button1.Text = "Yes";
        // 
        // _button2
        // 
        _button2.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _button2.Location = new Point(120, 14);
        _button2.Name = "_button2";
        _button2.Size = new Size(96, 32);
        _button2.TabIndex = 1;
        _button2.Text = "No";
        // 
        // _button3
        // 
        _button3.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _button3.Location = new Point(224, 14);
        _button3.Name = "_button3";
        _button3.Size = new Size(96, 32);
        _button3.TabIndex = 2;
        _button3.Text = "Cancel";
        // 
        // XMessageBoxForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        ClientSize = new Size(336, 168);
        Controls.Add(_message);
        Controls.Add(_bar);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        KeyPreview = true;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "XMessageBoxForm";
        ShowIcon = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Message";
        _bar.ResumeLayout(false);
        ResumeLayout(false);
    }

    private XUI.Controls.XLabel _message;
    private Panel _bar;
    private XUI.Controls.XButton _button1;
    private XUI.Controls.XButton _button2;
    private XUI.Controls.XButton _button3;
}
