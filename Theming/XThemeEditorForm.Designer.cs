#nullable disable

namespace XUI.Theming;

partial class XThemeEditorForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _editor = new XThemeEditor();
        _bar = new Panel();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _bar.SuspendLayout();
        SuspendLayout();
        // 
        // _editor
        // 
        _editor.Dock = DockStyle.Fill;
        _editor.Name = "_editor";
        _editor.TabIndex = 0;
        // 
        // _bar
        // 
        _bar.BackColor = Color.Transparent;
        _bar.Controls.Add(_ok);
        _bar.Controls.Add(_cancel);
        _bar.Dock = DockStyle.Bottom;
        _bar.Location = new Point(0, 744);
        _bar.Name = "_bar";
        _bar.Size = new Size(1180, 56);
        _bar.TabIndex = 1;
        // 
        // _ok
        // 
        _ok.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(946, 11);
        _ok.Name = "_ok";
        _ok.Size = new Size(110, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 0;
        _ok.Text = "Use theme";
        // 
        // _cancel
        // 
        _cancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(1064, 11);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 1;
        _cancel.Text = "Cancel";
        // 
        // XThemeEditorForm
        // 
        AcceptButton = _ok;
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(1180, 800);
        Controls.Add(_editor);
        Controls.Add(_bar);
        MinimizeBox = false;
        MinimumSize = new Size(820, 560);
        Name = "XThemeEditorForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Theme editor";
        FormClosing += XThemeEditorForm_FormClosing;
        _bar.ResumeLayout(false);
        ResumeLayout(false);
    }

    private XThemeEditor _editor;
    private Panel _bar;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
