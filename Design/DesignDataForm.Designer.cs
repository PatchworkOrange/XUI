#nullable disable

namespace XUI.Design;

partial class DesignDataForm
{
    /// <summary>
    /// Designer layout. Edit visually in the Windows Forms designer.
    /// </summary>
    private void InitializeComponent()
    {
        _content = new Panel();
        _editorHost = new Panel();
        _bottom = new Panel();
        _tip = new XUI.Controls.XLabel();
        _ok = new XUI.Controls.XButton();
        _cancel = new XUI.Controls.XButton();
        _content.SuspendLayout();
        _bottom.SuspendLayout();
        SuspendLayout();
        // 
        // _content
        // 
        _content.BackColor = Color.Transparent;
        _content.Controls.Add(_editorHost);
        _content.Controls.Add(_bottom);
        _content.Dock = DockStyle.Fill;
        _content.Name = "_content";
        _content.TabIndex = 0;
        // 
        // _editorHost
        // 
        _editorHost.BackColor = Color.Transparent;
        _editorHost.Dock = DockStyle.Fill;
        _editorHost.Name = "_editorHost";
        _editorHost.Padding = new Padding(10);
        _editorHost.TabIndex = 0;
        // 
        // _bottom
        // 
        _bottom.BackColor = Color.Transparent;
        _bottom.Controls.Add(_tip);
        _bottom.Controls.Add(_ok);
        _bottom.Controls.Add(_cancel);
        _bottom.Dock = DockStyle.Bottom;
        _bottom.Location = new Point(0, 584);
        _bottom.Name = "_bottom";
        _bottom.Size = new Size(1000, 56);
        _bottom.TabIndex = 1;
        // 
        // _tip
        // 
        _tip.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        _tip.AutoSize = false;
        _tip.Location = new Point(14, 18);
        _tip.Name = "_tip";
        _tip.Size = new Size(762, 24);
        _tip.Style = XUI.Controls.LabelStyle.Muted;
        // 
        // _ok
        // 
        _ok.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _ok.DialogResult = DialogResult.OK;
        _ok.Location = new Point(788, 11);
        _ok.Name = "_ok";
        _ok.Size = new Size(96, 34);
        _ok.Style = XUI.Controls.ButtonStyle.Primary;
        _ok.TabIndex = 0;
        _ok.Text = "OK";
        // 
        // _cancel
        // 
        _cancel.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _cancel.DialogResult = DialogResult.Cancel;
        _cancel.Location = new Point(892, 11);
        _cancel.Name = "_cancel";
        _cancel.Size = new Size(96, 34);
        _cancel.TabIndex = 1;
        _cancel.Text = "Cancel";
        // 
        // DesignDataForm
        // 
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        CancelButton = _cancel;
        ClientSize = new Size(1002, 674);
        Controls.Add(_content);
        MinimizeBox = false;
        Name = "DesignDataForm";
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        Text = "Design data";
        _content.ResumeLayout(false);
        _bottom.ResumeLayout(false);
        ResumeLayout(false);
    }

    private Panel _content;
    private Panel _editorHost;
    private Panel _bottom;
    private XUI.Controls.XLabel _tip;
    private XUI.Controls.XButton _ok;
    private XUI.Controls.XButton _cancel;
}
