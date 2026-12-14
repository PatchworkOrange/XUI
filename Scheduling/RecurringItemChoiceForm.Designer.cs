#nullable disable

namespace XUI.Scheduling;

partial class RecurringItemChoiceForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _message = new XUI.Controls.XLabel();
        _one = new XUI.Controls.XRadioButton();
        _all = new XUI.Controls.XRadioButton();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_message);
        _content.Controls.Add(_one);
        _content.Controls.Add(_all);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _message
        // 
        _message.AutoSize = false;
        _message.Location = new Point(20, 18);
        _message.Name = "_message";
        _message.Size = new Size(380, 40);
        _message.Text = "This is a recurring appointment.";
        // 
        // _one
        // 
        _one.AutoSize = true;
        _one.Checked = true;
        _one.Location = new Point(20, 60);
        _one.Name = "_one";
        _one.TabIndex = 1;
        _one.Text = "Open this occurrence";
        // 
        // _all
        // 
        _all.AutoSize = true;
        _all.Location = new Point(20, 90);
        _all.Name = "_all";
        _all.TabIndex = 2;
        _all.Text = "Open the series";
        // 
        // _ok
        // 
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(208, 128);
        _ok.Name = "_ok";
        _ok.Size = new Size(96, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 3;
        _ok.Text = "OK";
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(312, 128);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 4;
        _cancel.Text = "Cancel";
        // 
        // RecurringItemChoiceForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(422, 210);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "RecurringItemChoiceForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Recurring item";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _message;
    private XUI.Controls.XRadioButton _one;
    private XUI.Controls.XRadioButton _all;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
