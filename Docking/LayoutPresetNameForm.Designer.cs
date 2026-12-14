#nullable disable

namespace XUI.Docking;

partial class LayoutPresetNameForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _label = new XUI.Controls.XLabel();
        _box = new XUI.Controls.XTextBox();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_label);
        _content.Controls.Add(_box);
        _content.Controls.Add(_ok);
        _content.Controls.Add(_cancel);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _label
        // 
        _label.AutoSize = true;
        _label.Location = new Point(16, 16);
        _label.Name = "_label";
        _label.Text = "Layout name:";
        // 
        // _box
        // 
        _box.Location = new Point(16, 42);
        _box.Name = "_box";
        _box.Size = new Size(328, 34);
        _box.TabIndex = 1;
        // 
        // _ok
        // 
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(168, 92);
        _ok.Name = "_ok";
        _ok.Size = new Size(84, 32);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 2;
        _ok.Text = "Save";
        // 
        // _cancel
        // 
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(260, 92);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(84, 32);
        _cancel.TabIndex = 3;
        _cancel.Text = "Cancel";
        // 
        // LayoutPresetNameForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(362, 174);
        Controls.Add(_content);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Name = "LayoutPresetNameForm";
        ShowInTaskbar = false;
        Shown += LayoutPresetNameForm_Shown;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Save Window Layout";
        _content.ResumeLayout(false);
        _content.PerformLayout();
        ResumeLayout(false);
    }

    private Panel _content;
    private XUI.Controls.XLabel _label;
    private XUI.Controls.XTextBox _box;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
